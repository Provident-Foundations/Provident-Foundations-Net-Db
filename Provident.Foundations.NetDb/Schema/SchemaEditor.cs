using System.Data;
using System.Globalization;
using Provident.Foundations.NetDb.Transactions;

namespace Provident.Foundations.NetDb.Schema;

/// <summary>
/// Reads and changes the schema, recording how to undo each change.
/// </summary>
/// <remarks>
/// The editor takes no locks: callers run changes inside a write and reads inside a read or write.
/// The tracker records undo actions; see <see cref="ITransactionalDatabase"/> for failure behavior.
/// See <see cref="IDatabaseSchema"/> for schema operations.
/// </remarks>
/// <param name="catalog">The tables.</param>
/// <param name="tracker">Records each change and how to undo it.</param>
internal sealed class SchemaEditor(Catalog catalog, ChangeTracker tracker) : IDatabaseSchema
{
    /// <inheritdoc/>
    public int Count => catalog.Set.Tables.Count;

    /// <inheritdoc/>
    public IReadOnlyList<string> TableNames =>
        catalog.Tables.Select(t => t.TableName).Order(StringComparer.OrdinalIgnoreCase).ToList();

    /// <inheritdoc/>
    public void Add(DataTable table)
    {
        if (table.DataSet is not null)
        {
            throw new ArgumentException($"Table '{table.TableName}' already belongs to a DataSet.", nameof(table));
        }

        if (catalog.Find(table.TableName) is not null)
        {
            throw new InvalidOperationException($"Table '{table.TableName}' already exists.");
        }

        tracker.Do(() => catalog.Set.Tables.Add(table), () =>
        {
            catalog.Set.Tables.Remove(table);
            tracker.Unwatch(table);
        });
        tracker.Watch(table);
        tracker.AfterCommit(table.AcceptChanges);
    }

    /// <inheritdoc/>
    public void Clear()
    {
        foreach (string table in catalog.Tables.Select(t => t.TableName).ToList())
        {
            DropTable(table, cascade: true);
        }
    }

    /// <inheritdoc/>
    public void DropTable(string table, bool cascade = false)
    {
        DataTable t = catalog.Get(table);
        List<ForeignKeyConstraint> referencing = catalog.ForeignKeys().Where(fk => fk.RelatedTable == t && fk.Table != t).ToList();
        if (referencing.Count > 0 && !cascade)
        {
            throw new InvalidOperationException(
                $"Table '{t.TableName}' is referenced by foreign key '{referencing[0].ConstraintName}' on table '{referencing[0].Table!.TableName}'.");
        }

        // .NET will not remove a table that any foreign key touches, in either direction.
        foreach (ForeignKeyConstraint fk in referencing)
        {
            RemoveConstraint(fk.Table!, fk);
        }

        foreach (ForeignKeyConstraint fk in t.Constraints.OfType<ForeignKeyConstraint>().Where(fk => fk.RelatedTable != t).ToList())
        {
            RemoveConstraint(t, fk);
        }

        tracker.Do(() => catalog.Set.Tables.Remove(t), () => catalog.Set.Tables.Add(t));
        tracker.AfterCommit(() => tracker.Unwatch(t));
    }

    /// <inheritdoc/>
    public void RenameTable(string table, string newName)
    {
        DataTable t = catalog.Get(table);
        if (catalog.Find(newName) is { } other && other != t)
        {
            throw new InvalidOperationException($"Table '{other.TableName}' already exists.");
        }

        string oldName = t.TableName;
        tracker.Do(() => t.TableName = newName, () => t.TableName = oldName);
    }

    /// <inheritdoc/>
    public DataColumn AddColumn(string table, DataColumn column)
    {
        DataTable t = catalog.Get(table);
        if (column.Table is not null)
        {
            throw new ArgumentException($"Column '{column.ColumnName}' already belongs to table '{column.Table.TableName}'.", nameof(column));
        }

        if (t.FindColumn(column.ColumnName) is not null)
        {
            throw new InvalidOperationException($"Column '{column.ColumnName}' already exists in table '{t.TableName}'.");
        }

        if (!column.AllowDBNull && !column.AutoIncrement && column.DefaultValue is DBNull && t.LiveRows().Any())
        {
            throw new InvalidOperationException(
                $"Column '{column.ColumnName}' is NOT NULL with no default, and table '{t.TableName}' already has rows.");
        }

        // .NET leaves an added identity column empty in existing rows, so fill it before the null rule applies.
        bool allowNull = column.AllowDBNull;
        column.AllowDBNull = true;
        try
        {
            tracker.Do(() => t.Columns.Add(column), () =>
            {
                t.Columns.Remove(column);
                column.AllowDBNull = allowNull;
            });
        }
        catch
        {
            column.AllowDBNull = allowNull;
            throw;
        }
        if (column.AutoIncrement)
        {
            long next = column.AutoIncrementSeed;
            foreach (DataRow row in t.LiveRows())
            {
                row[column] = Convert.ChangeType(next, column.DataType, CultureInfo.InvariantCulture);
                next += column.AutoIncrementStep;
            }
        }
        column.AllowDBNull = allowNull;
        return column;
    }

    /// <inheritdoc/>
    public void DropColumn(string table, string column)
    {
        DataTable t = catalog.Get(table);
        DataColumn c = t.ColumnNamed(column);
        RequireUnused(c, "dropped");
        SetProperty(t, TableExtensions.DescriptionKeyFor(c.ColumnName), null);
        RemoveColumn(t, c);
    }

    /// <inheritdoc/>
    public void RenameColumn(string table, string column, string newName)
    {
        DataTable t = catalog.Get(table);
        DataColumn c = t.ColumnNamed(column);
        if (t.FindColumn(newName) is { } other && other != c)
        {
            throw new InvalidOperationException($"Column '{other.ColumnName}' already exists in table '{t.TableName}'.");
        }

        foreach ((string key, _, string[] columns) in t.PlainIndexes().ToList())
        {
            SetIndex(t, key, columns.Select(n => n.Equals(c.ColumnName, StringComparison.OrdinalIgnoreCase) ? newName : n).ToArray());
        }

        string oldName = c.ColumnName;
        if (t.ExtendedProperties[TableExtensions.DescriptionKeyFor(oldName)] is string description && !oldName.Equals(newName, StringComparison.Ordinal))
        {
            SetProperty(t, TableExtensions.DescriptionKeyFor(oldName), null);
            SetProperty(t, TableExtensions.DescriptionKeyFor(newName), description);
        }

        tracker.Do(() => c.ColumnName = newName, () => c.ColumnName = oldName);
    }

    /// <inheritdoc/>
    public void ChangeColumnType(string table, string column, Type type, int maxLength = -1)
    {
        DataTable t = catalog.Get(table);
        DataColumn c = t.ColumnNamed(column);
        maxLength = type == typeof(string) ? maxLength : -1;
        bool retype = type != c.DataType;
        if (retype)
        {
            RequireUnused(c, "given a new type");
            if (c.AutoIncrement && Type.GetTypeCode(type) is not (TypeCode.Int16 or TypeCode.Int32 or TypeCode.Int64 or TypeCode.Byte))
            {
                throw new InvalidOperationException($"Identity column '{c.ColumnName}' must stay an integer type.");
            }
        }

        object defaultValue = ColumnValues.Convert(c.DefaultValue, type, maxLength, $"The default of column '{c.ColumnName}'");
        List<DataRow> rows = t.LiveRows().ToList();
        var values = new object[rows.Count];
        for (int r = 0; r < values.Length; r++)
        {
            values[r] = ColumnValues.Convert(rows[r][c], type, maxLength, $"Row {r} of column '{c.ColumnName}'");
        }

        if (!retype)
        {
            int oldMaxLength = c.MaxLength;
            if (type == typeof(string))
            {
                tracker.Do(() => c.MaxLength = maxLength, () => c.MaxLength = oldMaxLength);
            }

            return;
        }

        if (t.Rows.Count == 0)
        {
            (Type oldType, int oldMaxLength, object oldDefault) = (c.DataType, c.MaxLength, c.DefaultValue);
            tracker.Do(() => Retype(c, type, maxLength, defaultValue), () => Retype(c, oldType, oldMaxLength, oldDefault));
            return;
        }

        string name = c.ColumnName, temporaryName = name + "\u0001retype";
        int ordinal = c.Ordinal;
        DataColumn replacement = new DataColumn(temporaryName, type)
        {
            AutoIncrement = c.AutoIncrement,
            AutoIncrementSeed = c.AutoIncrementSeed,
            AutoIncrementStep = c.AutoIncrementStep,
            ColumnMapping = c.ColumnMapping,
            DefaultValue = defaultValue,
            MaxLength = maxLength,
            Namespace = c.Namespace,
            Prefix = c.Prefix,
        };
        if (c.Caption != c.ColumnName)
        {
            replacement.Caption = c.Caption;
        }

        if (type == typeof(DateTime) && c.DataType == typeof(DateTime))
        {
            replacement.DateTimeMode = c.DateTimeMode;
        }

        foreach (object key in c.ExtendedProperties.Keys)
        {
            replacement.ExtendedProperties[key] = c.ExtendedProperties[key];
        }

        tracker.Do(() => t.Columns.Add(replacement), () => t.Columns.Remove(replacement));
        for (int r = 0; r < values.Length; r++)
        {
            rows[r][replacement] = values[r];
        }

        RemoveColumn(t, c);
        // The rename is undone first, so the old column can return under its own name.
        tracker.Do(() =>
        {
            replacement.ColumnName = name;
            replacement.SetOrdinal(ordinal);
            replacement.AllowDBNull = c.AllowDBNull;
            replacement.ReadOnly = c.ReadOnly;
        }, () => replacement.ColumnName = temporaryName);
    }

    /// <inheritdoc/>
    public void SetColumnNullable(string table, string column, bool allowNull)
    {
        DataTable t = catalog.Get(table);
        DataColumn c = t.ColumnNamed(column);
        if (allowNull && t.PrimaryKey.Contains(c))
        {
            throw new InvalidOperationException($"Column '{c.ColumnName}' is in the primary key and cannot allow nulls.");
        }

        if (!allowNull && t.LiveRows().Any(row => row[c] is DBNull))
        {
            throw new InvalidOperationException($"Column '{c.ColumnName}' of table '{t.TableName}' holds nulls.");
        }

        bool old = c.AllowDBNull;
        tracker.Do(() => c.AllowDBNull = allowNull, () => c.AllowDBNull = old);
    }

    /// <inheritdoc/>
    public void SetColumnDefault(string table, string column, object? value)
    {
        DataTable t = catalog.Get(table);
        DataColumn c = t.ColumnNamed(column);
        object converted = ColumnValues.Convert(value ?? DBNull.Value, c.DataType, c.MaxLength, $"The default of column '{c.ColumnName}'");
        if (c.AutoIncrement && converted is not DBNull)
        {
            throw new InvalidOperationException($"Identity column '{c.ColumnName}' cannot have a default.");
        }

        object old = c.DefaultValue;
        tracker.Do(() => c.DefaultValue = converted, () => c.DefaultValue = old);
    }

    /// <inheritdoc/>
    public UniqueConstraint SetPrimaryKey(string table, string? name, params string[] columns)
    {
        DataTable t = catalog.Get(table);
        DataColumn[] key = t.ColumnsNamed(columns);
        if (t.PrimaryKey.Length > 0)
        {
            throw new InvalidOperationException(
                $"Table '{t.TableName}' already has primary key '{t.Constraints.OfType<UniqueConstraint>().First(u => u.IsPrimaryKey).ConstraintName}'.");
        }

        if (key.FirstOrDefault(c => t.LiveRows().Any(row => row[c] is DBNull)) is { } nullable)
        {
            throw new InvalidOperationException($"Column '{nullable.ColumnName}' of table '{t.TableName}' holds nulls.");
        }

        UniqueConstraint constraint = new UniqueConstraint(t.NewKeyName(name, t.TableName + "_pkey"), key, isPrimaryKey: true);
        // A primary key makes its columns NOT NULL; undoing it must make them nullable again if they were.
        bool[] allowNull = key.Select(c => c.AllowDBNull).ToArray();
        tracker.Do(() => { }, () =>
        {
            for (int k = 0; k < key.Length; k++)
            {
                key[k].AllowDBNull = allowNull[k];
            }
        });
        AddConstraint(t, constraint);
        return constraint;
    }

    /// <inheritdoc/>
    public UniqueConstraint AddUnique(string table, string? name, params string[] columns)
    {
        DataTable t = catalog.Get(table);
        DataColumn[] key = t.ColumnsNamed(columns);
        if (t.Constraints.OfType<UniqueConstraint>().FirstOrDefault(u => u.Columns.SameAs(key)) is { } existing)
        {
            throw new InvalidOperationException($"Columns ({key.Names()}) of table '{t.TableName}' already form key '{existing.ConstraintName}'.");
        }

        UniqueConstraint constraint = new UniqueConstraint(t.NewKeyName(name, $"{t.TableName}_{string.Join('_', key.Select(c => c.ColumnName))}_key"), key);
        AddConstraint(t, constraint);
        return constraint;
    }

    /// <inheritdoc/>
    public ForeignKeyConstraint AddForeignKey(string? name, string childTable, string[] childColumns, string parentTable,
        string[]? parentColumns = null, Rule deleteRule = Rule.None, Rule updateRule = Rule.None)
    {
        DataTable child = catalog.Get(childTable), parent = catalog.Get(parentTable);
        DataColumn[] childKey = child.ColumnsNamed(childColumns);
        DataColumn[] parentKey = parentColumns is { Length: > 0 } ? parent.ColumnsNamed(parentColumns)
            : parent.PrimaryKey.Length > 0 ? parent.PrimaryKey
            : throw new InvalidOperationException($"Table '{parent.TableName}' has no primary key; name the referenced columns.");
        if (childKey.Length != parentKey.Length)
        {
            throw new InvalidOperationException(
                $"Foreign key ({childKey.Names()}) has {childKey.Length} columns but ({parentKey.Names()}) has {parentKey.Length}.");
        }

        for (int k = 0; k < childKey.Length; k++)
        {
            if (childKey[k].DataType != parentKey[k].DataType)
            {
                throw new InvalidOperationException(
                    $"Column '{childKey[k].ColumnName}' ({childKey[k].DataType.Name}) cannot reference '{parentKey[k].ColumnName}' ({parentKey[k].DataType.Name}).");
            }
        }
        // .NET would quietly make the parent columns unique; SQL requires that they already are.
        if (!parent.Constraints.OfType<UniqueConstraint>().Any(u => u.Columns.SameAs(parentKey)))
        {
            throw new InvalidOperationException($"Columns ({parentKey.Names()}) of table '{parent.TableName}' are not a primary key or unique key.");
        }

        string fkName = child.NewKeyName(name, $"{child.TableName}_{string.Join('_', childKey.Select(c => c.ColumnName))}_fkey");
        // .NET's default delete and update rules are Cascade; SQL's default is NO ACTION, so both are always set.
        ForeignKeyConstraint constraint = new ForeignKeyConstraint(fkName, parentKey, childKey)
        {
            DeleteRule = deleteRule,
            UpdateRule = updateRule,
            AcceptRejectRule = AcceptRejectRule.None,
        };
        AddConstraint(child, constraint);
        return constraint;
    }

    /// <inheritdoc/>
    public void DropConstraint(string table, string name)
    {
        DataTable t = catalog.Get(table);
        Constraint constraint = t.FindConstraint(name)
                                ?? throw new InvalidOperationException($"Table '{t.TableName}' has no constraint '{name}'.");
        if (constraint is UniqueConstraint unique
            && catalog.ForeignKeys().FirstOrDefault(fk => fk.RelatedTable == t && fk.RelatedColumns.SameAs(unique.Columns)) is { } fk)
        {
            throw new InvalidOperationException(
                $"Key '{unique.ConstraintName}' is referenced by foreign key '{fk.ConstraintName}' on table '{fk.Table!.TableName}'.");
        }

        RemoveConstraint(t, constraint);
    }

    /// <inheritdoc/>
    public void CreateIndex(string? name, string table, bool unique, params string[] columns)
    {
        if (unique)
        {
            AddUnique(table, name, columns);
            return;
        }
        DataTable t = catalog.Get(table);
        DataColumn[] key = t.ColumnsNamed(columns);
        string indexName = t.NewKeyName(name, $"{t.TableName}_{string.Join('_', key.Select(c => c.ColumnName))}_idx");
        SetIndex(t, TableExtensions.IndexKey + indexName, key.Select(c => c.ColumnName).ToArray());
    }

    /// <inheritdoc/>
    public void DropIndex(string name, string? table = null)
    {
        DataTable[] owners = catalog.IndexOwners(name, table);
        if (owners.Length == 0)
        {
            throw new InvalidOperationException($"Index '{name}' does not exist.");
        }

        if (owners.Length > 1)
        {
            throw new InvalidOperationException($"Index '{name}' exists in tables {string.Join(", ", owners.Select(o => $"'{o.TableName}'"))}; name the table.");
        }

        DataTable t = owners[0];
        if (t.PlainIndexes().FirstOrDefault(i => i.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) is { Key: { } key })
        {
            SetIndex(t, key, null);
        }
        else
        {
            DropConstraint(t.TableName, name);
        }
    }

    /// <inheritdoc/>
    public IReadOnlyList<(string Name, string[] Columns)> GetIndexes(string table) =>
        catalog.Get(table).PlainIndexes().Select(i => (i.Name, (string[])i.Columns.Clone())).ToList();

    /// <inheritdoc/>
    public string? GetDescription(string table, string? column = null)
    {
        DataTable t = catalog.Get(table);
        string? name = column is null ? null : t.ColumnNamed(column).ColumnName;
        return t.ExtendedProperties[TableExtensions.DescriptionKeyFor(name)] as string;
    }

    /// <inheritdoc/>
    public void SetDescription(string table, string? column, string? text)
    {
        DataTable t = catalog.Get(table);
        string? name = column is null ? null : t.ColumnNamed(column).ColumnName;
        SetProperty(t, TableExtensions.DescriptionKeyFor(name), string.IsNullOrEmpty(text) ? null : text);
    }

    /// <summary>
    /// Adds a constraint, recording its removal.
    /// </summary>
    /// <param name="table">The table that holds it (for a foreign key, the child).</param>
    /// <param name="constraint">The constraint.</param>
    /// <exception cref="InvalidOperationException">
    /// The rows break the constraint, or it clashes with one already there.
    /// </exception>
    private void AddConstraint(DataTable table, Constraint constraint)
    {
        try
        {
            tracker.Do(() => table.Constraints.Add(constraint), () => RemoveNow(table, constraint));
        }
        catch (Exception e) when (e is ArgumentException or DataException)
        {
            throw new InvalidOperationException(e.Message, e);
        }
    }

    /// <summary>
    /// Removes a constraint, recording how to put it back.
    /// </summary>
    /// <param name="table">The table that holds it (for a foreign key, the child).</param>
    /// <param name="constraint">The constraint.</param>
    private void RemoveConstraint(DataTable table, Constraint constraint) =>
        tracker.Do(() => RemoveNow(table, constraint), () => table.Constraints.Add(constraint));

    /// <summary>
    /// Removes a constraint; a primary key goes through <see cref="DataTable.PrimaryKey"/>, the only way .NET allows.
    /// </summary>
    /// <param name="table">The table that holds it.</param>
    /// <param name="constraint">The constraint.</param>
    private static void RemoveNow(DataTable table, Constraint constraint)
    {
        if (constraint is UniqueConstraint { IsPrimaryKey: true })
        {
            table.PrimaryKey = null;
        }
        else
        {
            table.Constraints.Remove(constraint);
        }
    }

    /// <summary>
    /// Removes a column, recording how to put it back with its values.
    /// </summary>
    /// <remarks>
    /// .NET forgets a removed column's values. The undo runs after the write's rows have been
    /// rejected, when each row that existed before the write is back to its original version, so
    /// the original values saved here are the ones to restore.
    /// </remarks>
    /// <param name="table">The table.</param>
    /// <param name="column">The column; nothing may use it.</param>
    private void RemoveColumn(DataTable table, DataColumn column)
    {
        int ordinal = column.Ordinal;
        List<(DataRow Row, object Value)> saved = column.Expression.Length > 0
            ? []
            : table.Rows.Cast<DataRow>().Where(row => row.HasVersion(DataRowVersion.Original))
                .Select(row => (row, row[column, DataRowVersion.Original])).ToList();
        tracker.Do(() => table.Columns.Remove(column), () =>
        {
            table.Columns.Add(column);
            column.SetOrdinal(ordinal);
            bool readOnly = column.ReadOnly;
            column.ReadOnly = false;
            foreach ((DataRow row, object value) in saved)
            {
                row[column] = value;
                row.AcceptChanges();
            }
            column.ReadOnly = readOnly;
        });
    }

    /// <summary>
    /// Sets or removes an entry in a table's extended properties, recording the previous one.
    /// </summary>
    /// <param name="table">The table.</param>
    /// <param name="key">The entry's key.</param>
    /// <param name="value">The value; null to remove the entry.</param>
    private void SetProperty(DataTable table, string key, object? value)
    {
        object? old = table.ExtendedProperties[key];
        if (Equals(old, value))
        {
            return;
        }

        tracker.Do(() => Put(value), () => Put(old));

        void Put(object? v)
        {
            if (v is null)
            {
                table.ExtendedProperties.Remove(key);
            }
            else
            {
                table.ExtendedProperties[key] = v;
            }
        }
    }

    /// <summary>
    /// Sets or removes a plain index's entry, recording the previous one.
    /// </summary>
    /// <param name="table">The table.</param>
    /// <param name="key">The entry's key: <see cref="TableExtensions.IndexKey"/> plus the index's name.</param>
    /// <param name="columns">The column names; null to remove the index.</param>
    private void SetIndex(DataTable table, string key, string[]? columns) => SetProperty(table, key, columns);

    /// <summary>
    /// Changes the type of a column that holds no rows, with its length limit and default.
    /// </summary>
    /// <param name="column">The column.</param>
    /// <param name="type">The new type.</param>
    /// <param name="maxLength">For a string column, the longest value allowed; -1 for no limit.</param>
    /// <param name="defaultValue">The default, already of <paramref name="type"/>.</param>
    private static void Retype(DataColumn column, Type type, int maxLength, object defaultValue)
    {
        column.DefaultValue = DBNull.Value;
        if (column.DataType == typeof(string))
        {
            column.MaxLength = -1;
        }

        column.DataType = type;
        if (type == typeof(string))
        {
            column.MaxLength = maxLength;
        }

        column.DefaultValue = defaultValue;
    }

    /// <summary>
    /// Refuses when a key, index or expression uses a column.
    /// </summary>
    /// <param name="column">The column.</param>
    /// <param name="change">What is to happen to the column, for the error message.</param>
    /// <exception cref="InvalidOperationException">
    /// Something uses the column.
    /// </exception>
    private void RequireUnused(DataColumn column, string change)
    {
        DataTable t = column.Table!;
        string? user =
            t.Constraints.OfType<UniqueConstraint>().FirstOrDefault(u => u.Columns.Contains(column)) is { } unique ? $"key '{unique.ConstraintName}'"
            : t.Constraints.OfType<ForeignKeyConstraint>().FirstOrDefault(fk => fk.Columns.Contains(column)) is { } own ? $"foreign key '{own.ConstraintName}'"
            : catalog.ForeignKeys().FirstOrDefault(fk => fk.RelatedColumns.Contains(column)) is { } other
                ? $"foreign key '{other.ConstraintName}' on table '{other.Table!.TableName}'"
            : t.PlainIndexes().FirstOrDefault(i => i.Columns.Contains(column.ColumnName, StringComparer.OrdinalIgnoreCase)) is { Name: { } index }
                ? $"index '{index}'"
            : !t.Columns.CanRemove(column) ? "an expression column"
            : null;
        if (user is not null)
        {
            throw new InvalidOperationException($"Column '{column.ColumnName}' of table '{t.TableName}' cannot be {change}: {user} uses it.");
        }
    }
}
