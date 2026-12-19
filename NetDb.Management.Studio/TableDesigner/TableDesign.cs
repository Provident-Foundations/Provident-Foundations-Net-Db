namespace NetDb.Management.Studio.TableDesigner;

/// <summary>
/// The editable design of one table: its columns, keys, indexes, relationships and descriptions.
/// </summary>
/// <remarks>
/// A design loaded from a database keeps a copy of how the table was (<see cref="Original"/>), so the
/// script builder can work out what changed. Every edit goes through this class or the column,
/// index and key objects it holds; undo works on whole copies made with <see cref="Clone"/>.
/// </remarks>
public sealed class TableDesign
{
    #region Public Properties
    /// <summary>
    /// Gets or sets the table's name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the table's description.
    /// </summary>
    public string? Description
    {
        get; set;
    }

    /// <summary>
    /// Gets or sets the primary key's name; null or empty for the default, <see cref="DefaultPrimaryKeyName"/>.
    /// </summary>
    public string? PrimaryKeyName
    {
        get; set;
    }

    /// <summary>
    /// Gets the columns, in order.
    /// </summary>
    public List<ColumnDesign> Columns { get; } = [];

    /// <summary>
    /// Gets the plain indexes and unique keys, other than the primary key.
    /// </summary>
    public List<IndexDesign> Indexes { get; } = [];

    /// <summary>
    /// Gets the foreign keys.
    /// </summary>
    public List<ForeignKeyDesign> ForeignKeys { get; } = [];

    /// <summary>
    /// Gets how the table was when it was loaded; null for a table that has not been created.
    /// </summary>
    public TableDesign? Original
    {
        get; private set;
    }

    /// <summary>
    /// Gets a value indicating whether the table has not been created yet.
    /// </summary>
    public bool IsNew => Original is null;

    /// <summary>
    /// Gets a value indicating whether columns may be moved. The engine cannot reorder the columns of a saved table.
    /// </summary>
    public bool CanReorderColumns => IsNew;

    /// <summary>
    /// Gets the name the primary key gets when none is given.
    /// </summary>
    public string DefaultPrimaryKeyName => "PK_" + Name;

    /// <summary>
    /// Gets the columns of the primary key, in table order.
    /// </summary>
    public IEnumerable<ColumnDesign> PrimaryKeyColumns => Columns.Where(c => c.IsPrimaryKey);
    #endregion

    #region Public Methods / Functions
    /// <summary>
    /// Copies the design, including how the table was loaded.
    /// </summary>
    /// <returns>The copy.</returns>
    public TableDesign Clone()
    {
        TableDesign copy = CloneWithoutOriginal();
        copy.Original = Original;
        return copy;
    }

    /// <summary>
    /// Records the design as it is now as how the table is saved.
    /// </summary>
    /// <remarks>
    /// Used by the loader, which gives every column, index and key its saved name first.
    /// </remarks>
    public void MarkAsLoaded() => Original = CloneWithoutOriginal();

    /// <summary>
    /// Adds a column.
    /// </summary>
    /// <param name="name">The column's name.</param>
    /// <param name="index">Where to put it; null for the end.</param>
    /// <returns>The column.</returns>
    /// <exception cref="InvalidOperationException">An index is given for a saved table, which cannot reorder its columns.</exception>
    public ColumnDesign AddColumn(string name, int? index = null)
    {
        if (index is not null && index != Columns.Count && !CanReorderColumns)
        {
            throw new InvalidOperationException("Columns can only be added at the end of a saved table.");
        }

        var column = new ColumnDesign { Name = name };
        Columns.Insert(index ?? Columns.Count, column);
        return column;
    }

    /// <summary>
    /// Removes a column, and the parts of indexes and relationships that use it.
    /// </summary>
    /// <param name="column">The column.</param>
    /// <returns>A description of each index and relationship that changed or went with it.</returns>
    public IReadOnlyList<string> RemoveColumn(ColumnDesign column)
    {
        var effects = new List<string>();
        Columns.Remove(column);
        foreach (IndexDesign index in Indexes.ToList())
        {
            if (index.Columns.RemoveAll(n => n.Equals(column.Name, StringComparison.OrdinalIgnoreCase)) == 0)
            {
                continue;
            }

            if (index.Columns.Count == 0)
            {
                Indexes.Remove(index);
                effects.Add($"Index '{index.Name}' was removed because it only used '{column.Name}'.");
            }
            else
            {
                effects.Add($"'{column.Name}' was removed from index '{index.Name}'.");
            }
        }

        foreach (ForeignKeyDesign key in ForeignKeys.ToList())
        {
            if (key.Columns.Contains(column.Name, StringComparer.OrdinalIgnoreCase))
            {
                ForeignKeys.Remove(key);
                effects.Add($"Relationship '{key.Name}' was removed because it used '{column.Name}'.");
            }
        }

        return effects;
    }

    /// <summary>
    /// Renames a column, and the references to it in indexes and relationships.
    /// </summary>
    /// <param name="column">The column.</param>
    /// <param name="newName">The new name.</param>
    public void RenameColumn(ColumnDesign column, string newName)
    {
        string oldName = column.Name;
        column.Name = newName;
        foreach (List<string> columns in Indexes.Select(i => i.Columns).Concat(ForeignKeys.Select(k => k.Columns)))
        {
            for (int i = 0; i < columns.Count; i++)
            {
                if (columns[i].Equals(oldName, StringComparison.OrdinalIgnoreCase))
                {
                    columns[i] = newName;
                }
            }
        }
    }

    /// <summary>
    /// Moves a column.
    /// </summary>
    /// <param name="from">Its current position.</param>
    /// <param name="to">Its new position.</param>
    /// <exception cref="InvalidOperationException">The table has been saved, and the engine cannot reorder its columns.</exception>
    public void MoveColumn(int from, int to)
    {
        if (!CanReorderColumns)
        {
            throw new InvalidOperationException("The columns of a saved table cannot be reordered.");
        }

        ColumnDesign column = Columns[from];
        Columns.RemoveAt(from);
        Columns.Insert(Math.Clamp(to, 0, Columns.Count), column);
    }

    /// <summary>
    /// Makes the given columns the primary key.
    /// </summary>
    /// <param name="columns">The columns; none removes the primary key.</param>
    public void SetPrimaryKey(IEnumerable<ColumnDesign> columns)
    {
        HashSet<ColumnDesign> keyed = [.. columns];
        foreach (ColumnDesign column in Columns)
        {
            column.IsPrimaryKey = keyed.Contains(column);
        }

        Normalize();
    }

    /// <summary>
    /// Makes the design consistent: key and identity columns refuse nulls, identity columns have no default,
    /// and only integer columns are identities.
    /// </summary>
    public void Normalize()
    {
        foreach (ColumnDesign column in Columns)
        {
            if (!column.Type.IsInteger)
            {
                column.Identity = false;
            }

            if (column.Identity)
            {
                column.Default = null;
            }

            if (column.IsPrimaryKey || column.Identity)
            {
                column.AllowNull = false;
            }
        }
    }

    /// <summary>
    /// Finds a column by name, ignoring case.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns>The column, or null.</returns>
    public ColumnDesign? FindColumn(string name) => Columns.FirstOrDefault(c => c.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Chooses a column name that no other column has.
    /// </summary>
    /// <param name="prefix">The start of the name.</param>
    /// <returns>The prefix followed by the lowest number that makes it unique.</returns>
    public string NewColumnName(string prefix = "Column")
    {
        int number = 1;
        while (FindColumn(prefix + number.ToString(System.Globalization.CultureInfo.InvariantCulture)) is not null)
        {
            number++;
        }

        return prefix + number.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Chooses a name for a new index or relationship that nothing in the table uses.
    /// </summary>
    /// <param name="prefix">The start of the name.</param>
    /// <returns>The prefix, with a number added if it is taken.</returns>
    public string NewKeyName(string prefix)
    {
        HashSet<string> taken = new(StringComparer.OrdinalIgnoreCase)
        {
            string.IsNullOrEmpty(PrimaryKeyName) ? DefaultPrimaryKeyName : PrimaryKeyName,
        };
        taken.UnionWith(Indexes.Select(i => i.Name));
        taken.UnionWith(ForeignKeys.Select(k => k.Name));
        string candidate = prefix;
        for (int number = 2; taken.Contains(candidate); number++)
        {
            candidate = prefix + "_" + number.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        return candidate;
    }
    #endregion

    #region Private Methods / Functions
    private TableDesign CloneWithoutOriginal()
    {
        var copy = new TableDesign { Name = Name, Description = Description, PrimaryKeyName = PrimaryKeyName };
        copy.Columns.AddRange(Columns.Select(c => c.Clone()));
        copy.Indexes.AddRange(Indexes.Select(i => i.Clone()));
        copy.ForeignKeys.AddRange(ForeignKeys.Select(k => k.Clone()));
        return copy;
    }
    #endregion
}
