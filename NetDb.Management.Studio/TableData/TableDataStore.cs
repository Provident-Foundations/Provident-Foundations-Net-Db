using System.Data;
using NetDb.Management.Studio.TableDesigner;
using Provident.Foundations.NetDb;

namespace NetDb.Management.Studio.TableData;

/// <summary>
/// Describes a column of a table whose rows the data grid shows.
/// </summary>
/// <param name="Name">The column's name.</param>
/// <param name="ClrType">The .NET type of the column's values.</param>
/// <param name="AllowNull">True when the column accepts NULL.</param>
/// <param name="Identity">True when the database generates the column's values.</param>
/// <param name="HasDefault">True when the column has a default value.</param>
/// <param name="IsPrimaryKey">True when the column is part of the primary key.</param>
/// <param name="MaxLength">The longest text the column holds; -1 for no limit.</param>
internal sealed record TableDataColumn(string Name, Type ClrType, bool AllowNull, bool Identity, bool HasDefault, bool IsPrimaryKey, int MaxLength)
{
    /// <summary>
    /// Gets a value indicating whether the grid can edit the column's values.
    /// </summary>
    public bool IsEditable => !Identity && CellValueText.IsSupported(ClrType);

    /// <summary>
    /// Gets the column's type as the type-name setting of the designer asks to show it.
    /// </summary>
    public string TypeText => TypeCatalog.All.FirstOrDefault(t => t.ClrType == ClrType)?.NameFor(TypeCatalog.Naming) ?? ClrType.Name;

    /// <summary>
    /// Gets a description of the column for a tooltip.
    /// </summary>
    public string Summary
    {
        get
        {
            List<string> parts = [TypeText];
            if (ClrType == typeof(string) && MaxLength > 0)
            {
                parts[0] += $"({MaxLength})";
            }

            if (IsPrimaryKey)
            {
                parts.Add("primary key");
            }

            if (Identity)
            {
                parts.Add("identity");
            }

            parts.Add(AllowNull ? "allows NULL" : "required");
            if (HasDefault)
            {
                parts.Add("has a default");
            }

            return string.Join("  •  ", parts);
        }
    }
}

/// <summary>
/// Rows read from a table.
/// </summary>
/// <param name="Rows">The rows; each holds one value for each column, null for NULL.</param>
/// <param name="TotalRows">The number of rows the table holds.</param>
internal sealed record TableDataPage(IReadOnlyList<object?[]> Rows, long TotalRows)
{
    /// <summary>
    /// Gets a value indicating whether the table holds more rows than were read.
    /// </summary>
    public bool IsPartial => TotalRows > Rows.Count;
}

/// <summary>
/// Reads, adds, changes and deletes the rows of one table, one statement at a time, through the database's own SQL.
/// </summary>
/// <remarks>
/// Rows are found by the primary key. A table without a key can still be edited, but only a row that has no identical
/// twin, because there would be no way to tell which of the two a statement should change.
/// </remarks>
internal sealed class TableDataStore
{
    #region Private Member Declarations
    private readonly Database _database;
    #endregion

    #region Constructor / Dispose Methods
    /// <summary>
    /// Initializes a store and reads the table's columns.
    /// </summary>
    /// <param name="database">The database that holds the table.</param>
    /// <param name="tableName">The table's name.</param>
    /// <exception cref="InvalidOperationException">The table does not exist.</exception>
    public TableDataStore(Database database, string tableName)
    {
        _database = database;
        (TableName, Columns) = database.Read(() =>
        {
            DataTable table = database.Table(tableName);
            HashSet<string> keys = table.PrimaryKey.Select(c => c.ColumnName).ToHashSet(StringComparer.OrdinalIgnoreCase);
            List<TableDataColumn> columns = table.Columns.Cast<DataColumn>().Select(c => new TableDataColumn(
                c.ColumnName,
                c.DataType,
                c.AllowDBNull,
                c.AutoIncrement,
                !c.AutoIncrement && c.DefaultValue is not null and not DBNull,
                keys.Contains(c.ColumnName),
                c.MaxLength)).ToList();
            return (table.TableName, (IReadOnlyList<TableDataColumn>)columns);
        });
    }
    #endregion

    #region Public Properties
    /// <summary>
    /// Gets the table's name.
    /// </summary>
    public string TableName
    {
        get;
    }

    /// <summary>
    /// Gets the table's columns.
    /// </summary>
    public IReadOnlyList<TableDataColumn> Columns
    {
        get;
    }

    /// <summary>
    /// Gets a value indicating whether the table has a primary key.
    /// </summary>
    public bool HasKey => Columns.Any(c => c.IsPrimaryKey);
    #endregion

    #region Public Methods / Functions
    /// <summary>
    /// Reads rows from the table.
    /// </summary>
    /// <param name="limit">The most rows to read; zero or less for all of them.</param>
    /// <returns>The rows, in key order when the table has a key, and the table's total number of rows.</returns>
    public TableDataPage Load(int limit)
    {
        string top = limit > 0 ? $"TOP {limit} " : string.Empty;
        string order = HasKey ? " ORDER BY " + string.Join(", ", Columns.Where(c => c.IsPrimaryKey).Select(c => SqlText.Quote(c.Name))) : string.Empty;
        DataTable result = _database.Query($"SELECT {top}* FROM {SqlText.Quote(TableName)}{order}");
        var rows = new List<object?[]>(result.Rows.Count);
        foreach (DataRow row in result.Rows)
        {
            rows.Add(ReadRow(row));
        }

        long total = Convert.ToInt64(_database.Scalar($"SELECT COUNT(*) FROM {SqlText.Quote(TableName)}"), System.Globalization.CultureInfo.InvariantCulture);
        return new TableDataPage(rows, Math.Max(total, rows.Count));
    }

    /// <summary>
    /// Adds a row.
    /// </summary>
    /// <param name="values">The new row's values, one for each column; null for NULL.</param>
    /// <returns>The row as the table stores it, with its generated and default values.</returns>
    /// <remarks>
    /// A column with a null value that is an identity, or has a default, is left out of the statement, so the table fills it in.
    /// </remarks>
    public object?[] Insert(object?[] values)
    {
        CheckLength(values);
        var parameters = new Dictionary<string, object?>();
        List<string> names = [];
        List<string> markers = [];
        for (int i = 0; i < Columns.Count; i++)
        {
            TableDataColumn column = Columns[i];
            if (!column.IsEditable || (values[i] is null && column.HasDefault))
            {
                continue;
            }

            names.Add(SqlText.Quote(column.Name));
            markers.Add("@v" + i);
            // A check box cannot show "empty", so an untouched required yes/no column is added as "no".
            parameters["v" + i] = values[i] is null && column.ClrType == typeof(bool) && !column.AllowNull ? false : values[i];
        }

        string sql = names.Count == 0
            ? $"INSERT INTO {SqlText.Quote(TableName)} DEFAULT VALUES RETURNING *"
            : $"INSERT INTO {SqlText.Quote(TableName)} ({string.Join(", ", names)}) VALUES ({string.Join(", ", markers)}) RETURNING *";
        return ReadStored(_database.Query(sql, parameters), "The row was not added.");
    }

    /// <summary>
    /// Changes a row.
    /// </summary>
    /// <param name="stored">The row as it was last read, which finds the row to change.</param>
    /// <param name="values">The row's new values; null for NULL.</param>
    /// <returns>The row as the table now stores it.</returns>
    /// <exception cref="InvalidOperationException">The row is gone, or cannot be told from another.</exception>
    public object?[] Update(object?[] stored, object?[] values)
    {
        CheckLength(stored);
        CheckLength(values);
        var parameters = new Dictionary<string, object?>();
        List<string> sets = [];
        for (int i = 0; i < Columns.Count; i++)
        {
            if (Columns[i].IsEditable && !CellValueText.AreEqual(stored[i], values[i]))
            {
                sets.Add($"{SqlText.Quote(Columns[i].Name)} = @v{i}");
                parameters["v" + i] = values[i];
            }
        }

        if (sets.Count == 0)
        {
            return stored;
        }

        string where = BuildWhere(stored, parameters);
        EnsureSingle(where, parameters, stored);
        string sql = $"UPDATE {SqlText.Quote(TableName)} SET {string.Join(", ", sets)} WHERE {where} RETURNING *";
        return ReadStored(_database.Query(sql, parameters), "The row no longer exists, so it was not changed. Refresh to see the table as it is now.");
    }

    /// <summary>
    /// Deletes rows.
    /// </summary>
    /// <param name="rows">The rows as they were last read.</param>
    /// <returns>The number of rows deleted.</returns>
    /// <exception cref="InvalidOperationException">A row cannot be told from another; nothing is deleted.</exception>
    public int Delete(IReadOnlyList<object?[]> rows)
    {
        if (rows.Count == 0)
        {
            return 0;
        }

        var parameters = new Dictionary<string, object?>();
        List<string> statements = [];
        for (int r = 0; r < rows.Count; r++)
        {
            CheckLength(rows[r]);
            string where = BuildWhere(rows[r], parameters, "r" + r + "_");
            EnsureSingle(where, parameters, rows[r]);
            statements.Add($"DELETE FROM {SqlText.Quote(TableName)} WHERE {where}");
        }

        return _database.Execute(string.Join(";\n", statements), parameters);
    }
    #endregion

    #region Private Methods / Functions
    private object?[] ReadStored(DataTable returned, string missing)
    {
        if (returned.Rows.Count == 0)
        {
            throw new InvalidOperationException(missing);
        }

        return ReadRow(returned.Rows[0]);
    }

    private object?[] ReadRow(DataRow row)
    {
        var values = new object?[Columns.Count];
        for (int i = 0; i < values.Length; i++)
        {
            object value = row[i];
            values[i] = value is DBNull ? null : value;
        }

        return values;
    }

    private string BuildWhere(object?[] stored, Dictionary<string, object?> parameters, string prefix = "k")
    {
        IEnumerable<(TableDataColumn Column, int Index)> matching = Columns.Select((c, i) => (c, i)).Where(x => x.c.IsPrimaryKey);
        if (!HasKey)
        {
            matching = Columns.Select((c, i) => (c, i)).Where(x => x.c.IsEditable || x.c.Identity);
        }

        List<string> terms = [];
        foreach ((TableDataColumn column, int index) in matching)
        {
            if (stored[index] is null)
            {
                terms.Add($"{SqlText.Quote(column.Name)} IS NULL");
            }
            else
            {
                string name = prefix + index;
                terms.Add($"{SqlText.Quote(column.Name)} = @{name}");
                parameters[name] = stored[index];
            }
        }

        return terms.Count == 0 ? "1 = 1" : string.Join(" AND ", terms);
    }

    private void EnsureSingle(string where, Dictionary<string, object?> parameters, object?[] stored)
    {
        if (HasKey)
        {
            return;
        }

        long matches = Convert.ToInt64(_database.Scalar($"SELECT COUNT(*) FROM {SqlText.Quote(TableName)} WHERE {where}", parameters),
            System.Globalization.CultureInfo.InvariantCulture);
        if (matches > 1)
        {
            throw new InvalidOperationException(
                $"{matches} rows in '{TableName}' are identical to this one, so the table cannot tell which to change. Give the table a primary key to edit these rows.");
        }

        if (matches == 0)
        {
            throw new InvalidOperationException("The row no longer exists, so it was not changed. Refresh to see the table as it is now.");
        }
    }

    private void CheckLength(object?[] values)
    {
        if (values.Length != Columns.Count)
        {
            throw new ArgumentException($"A row of '{TableName}' has {Columns.Count} values, not {values.Length}.", nameof(values));
        }
    }
    #endregion
}
