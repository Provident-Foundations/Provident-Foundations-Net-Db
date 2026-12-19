using System.Text;

namespace NetDb.Management.Studio.TableDesigner;

/// <summary>
/// Writes the SQL that creates a designed table, or that changes a saved table to match its design.
/// </summary>
/// <remarks>
/// The script is what the designer's SQL Preview shows and what saving runs, so the preview is always exact.
/// A saved table is changed in this order: rename the table, drop the keys and columns that go, rename
/// columns, change types, nullability and defaults, add columns, add keys and indexes, then write descriptions.
/// </remarks>
public static class TableDesignScriptBuilder
{
    #region Public Methods / Functions
    /// <summary>
    /// Writes the statements, each without its terminator.
    /// </summary>
    /// <param name="design">The design; it must pass <see cref="TableDesignValidator"/>.</param>
    /// <returns>The statements in the order they must run; empty when a saved table has not changed.</returns>
    /// <exception cref="InvalidOperationException">A default in the design is not valid for its column.</exception>
    public static IReadOnlyList<string> Statements(TableDesign design) =>
        design.Original is null ? CreateStatements(design) : AlterStatements(design, design.Original);

    /// <summary>
    /// Writes the script.
    /// </summary>
    /// <param name="design">The design.</param>
    /// <returns>The statements, each ending in a semicolon, or an empty string when nothing changed.</returns>
    public static string Build(TableDesign design)
    {
        var script = new StringBuilder();
        foreach (string statement in Statements(design))
        {
            script.Append(statement).Append(';').AppendLine();
        }

        return script.ToString();
    }

    /// <summary>
    /// Tells whether saving the design would change the database.
    /// </summary>
    /// <param name="design">The design.</param>
    /// <returns>True for a table that has not been created, or a saved table that was edited.</returns>
    public static bool HasChanges(TableDesign design) => design.Original is null || Statements(design).Count > 0;
    #endregion

    #region Private Methods / Functions
    private static List<string> CreateStatements(TableDesign design)
    {
        var statements = new List<string>();
        var lines = design.Columns.Select(c => "    " + ColumnSql(c)).ToList();
        if (design.PrimaryKeyColumns.Any())
        {
            lines.Add($"    CONSTRAINT {SqlText.Quote(PrimaryKeyName(design))} PRIMARY KEY ({SqlText.Names(design.PrimaryKeyColumns.Select(c => c.Name))})");
        }

        lines.AddRange(design.ForeignKeys.Select(k => "    " + ForeignKeySql(k)));
        statements.Add($"CREATE TABLE {SqlText.Quote(design.Name)} (\r\n{string.Join(",\r\n", lines)}\r\n)");
        statements.AddRange(design.Indexes.Select(i => CreateIndexSql(design.Name, i)));
        AddDescriptions(design, null, statements);
        return statements;
    }

    private static List<string> AlterStatements(TableDesign design, TableDesign original)
    {
        var statements = new List<string>();
        string table = original.Name;
        if (!string.Equals(design.Name, original.Name, StringComparison.Ordinal))
        {
            statements.Add($"ALTER TABLE {SqlText.Quote(table)} RENAME TO {SqlText.Quote(design.Name)}");
            table = design.Name;
        }

        Dictionary<string, ColumnDesign> byOriginal = design.Columns.Where(c => c.OriginalName is not null)
            .ToDictionary(c => c.OriginalName!, StringComparer.OrdinalIgnoreCase);
        HashSet<string> retyped = original.Columns
            .Where(o => byOriginal.TryGetValue(o.Name, out ColumnDesign? c) && c.IsRetypedFrom(o))
            .Select(o => o.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);

        (List<IndexDesign> dropIndexes, List<IndexDesign> createIndexes) = DiffIndexes(design, original, byOriginal, retyped);
        (List<ForeignKeyDesign> dropKeys, List<ForeignKeyDesign> createKeys) = DiffForeignKeys(design, original, byOriginal, retyped);
        bool rebuildPrimaryKey = PrimaryKeyChanged(design, original, byOriginal, retyped);

        statements.AddRange(dropKeys.Select(k => $"ALTER TABLE {SqlText.Quote(table)} DROP CONSTRAINT {SqlText.Quote(k.Name)}"));
        statements.AddRange(dropIndexes.Select(i => $"DROP INDEX {SqlText.Quote(i.Name)} ON {SqlText.Quote(table)}"));
        if (rebuildPrimaryKey && original.PrimaryKeyColumns.Any())
        {
            statements.Add($"ALTER TABLE {SqlText.Quote(table)} DROP CONSTRAINT {SqlText.Quote(PrimaryKeyName(original))}");
        }

        foreach (ColumnDesign gone in original.Columns.Where(o => !byOriginal.ContainsKey(o.Name)))
        {
            statements.Add($"ALTER TABLE {SqlText.Quote(table)} DROP COLUMN {SqlText.Quote(gone.Name)}");
        }

        AddRenames(design, table, statements);
        AddColumnChanges(design, original, byOriginal, table, statements);
        foreach (ColumnDesign added in design.Columns.Where(c => c.OriginalName is null))
        {
            statements.Add($"ALTER TABLE {SqlText.Quote(table)} ADD {ColumnSql(added)}");
        }

        if (rebuildPrimaryKey && design.PrimaryKeyColumns.Any())
        {
            statements.Add($"ALTER TABLE {SqlText.Quote(table)} ADD CONSTRAINT {SqlText.Quote(PrimaryKeyName(design, original))} PRIMARY KEY ({SqlText.Names(design.PrimaryKeyColumns.Select(c => c.Name))})");
        }

        statements.AddRange(createIndexes.Select(i => CreateIndexSql(table, i)));
        statements.AddRange(createKeys.Select(k => $"ALTER TABLE {SqlText.Quote(table)} ADD {ForeignKeySql(k)}"));
        AddDescriptions(design, original, statements);
        return statements;
    }

    private static void AddRenames(TableDesign design, string table, List<string> statements)
    {
        List<ColumnDesign> renames = design.Columns
            .Where(c => c.OriginalName is not null && !string.Equals(c.OriginalName, c.Name, StringComparison.Ordinal)).ToList();
        bool needsTemporaryNames = renames.Any(r => renames.Any(o => o != r && string.Equals(o.OriginalName, r.Name, StringComparison.OrdinalIgnoreCase)));
        if (!needsTemporaryNames)
        {
            statements.AddRange(renames.Select(c => RenameSql(table, c.OriginalName!, c.Name)));
            return;
        }

        for (int i = 0; i < renames.Count; i++)
        {
            statements.Add(RenameSql(table, renames[i].OriginalName!, $"__rename_{i}"));
        }

        for (int i = 0; i < renames.Count; i++)
        {
            statements.Add(RenameSql(table, $"__rename_{i}", renames[i].Name));
        }
    }

    private static void AddColumnChanges(TableDesign design, TableDesign original, Dictionary<string, ColumnDesign> byOriginal, string table, List<string> statements)
    {
        string alter = $"ALTER TABLE {SqlText.Quote(table)} ALTER COLUMN ";
        var changed = original.Columns
            .Where(o => byOriginal.ContainsKey(o.Name))
            .Select(o => (Old: o, New: byOriginal[o.Name]))
            .ToList();

        foreach ((_, ColumnDesign column) in changed.Where(c => c.New.IsRetypedFrom(c.Old) && !c.Old.Identity && DefaultLiteral(c.Old) is not null))
        {
            statements.Add($"{alter}{SqlText.Quote(column.Name)} DROP DEFAULT");
        }

        foreach ((_, ColumnDesign column) in changed.Where(c => !c.New.SameTypeAs(c.Old)))
        {
            statements.Add($"{alter}{SqlText.Quote(column.Name)} TYPE {column.TypeText()}");
        }

        foreach ((_, ColumnDesign column) in changed.Where(c => c.New.AllowNull != c.Old.AllowNull))
        {
            statements.Add($"{alter}{SqlText.Quote(column.Name)} {(column.AllowNull ? "DROP" : "SET")} NOT NULL");
        }

        foreach ((ColumnDesign old, ColumnDesign column) in changed.Where(c => !c.New.Identity))
        {
            string? literal = DefaultLiteral(column);
            bool retyped = column.IsRetypedFrom(old);
            bool differs = !string.Equals(literal, DefaultLiteral(old), StringComparison.Ordinal);
            if (literal is not null && (differs || retyped))
            {
                statements.Add($"{alter}{SqlText.Quote(column.Name)} SET DEFAULT {literal}");
            }
            else if (literal is null && differs && !retyped)
            {
                statements.Add($"{alter}{SqlText.Quote(column.Name)} DROP DEFAULT");
            }
        }
    }

    private static (List<IndexDesign> Drop, List<IndexDesign> Create) DiffIndexes(TableDesign design, TableDesign original,
        Dictionary<string, ColumnDesign> byOriginal, HashSet<string> retyped)
    {
        var drop = new List<IndexDesign>();
        var create = new List<IndexDesign>();
        foreach (IndexDesign old in original.Indexes)
        {
            IndexDesign? current = design.Indexes.FirstOrDefault(i => string.Equals(i.OriginalName, old.Name, StringComparison.OrdinalIgnoreCase));
            bool same = current is not null && string.Equals(current.Name, old.Name, StringComparison.Ordinal) && current.IsUnique == old.IsUnique
                        && SameColumns(old.Columns, current.Columns, byOriginal) && !old.Columns.Any(retyped.Contains);
            if (!same)
            {
                drop.Add(old);
                if (current is not null)
                {
                    create.Add(current);
                }
            }
        }

        create.AddRange(design.Indexes.Where(i => i.OriginalName is null));
        return (drop, create);
    }

    private static (List<ForeignKeyDesign> Drop, List<ForeignKeyDesign> Create) DiffForeignKeys(TableDesign design, TableDesign original,
        Dictionary<string, ColumnDesign> byOriginal, HashSet<string> retyped)
    {
        var drop = new List<ForeignKeyDesign>();
        var create = new List<ForeignKeyDesign>();
        foreach (ForeignKeyDesign old in original.ForeignKeys)
        {
            ForeignKeyDesign? current = design.ForeignKeys.FirstOrDefault(k => string.Equals(k.OriginalName, old.Name, StringComparison.OrdinalIgnoreCase));
            bool same = current is not null && string.Equals(current.Name, old.Name, StringComparison.Ordinal)
                        && string.Equals(current.ParentTable, old.ParentTable, StringComparison.OrdinalIgnoreCase)
                        && current.ParentColumns.SequenceEqual(old.ParentColumns, StringComparer.OrdinalIgnoreCase)
                        && current.DeleteRule == old.DeleteRule && current.UpdateRule == old.UpdateRule
                        && SameColumns(old.Columns, current.Columns, byOriginal) && !old.Columns.Any(retyped.Contains);
            if (!same)
            {
                drop.Add(old);
                if (current is not null)
                {
                    create.Add(current);
                }
            }
        }

        create.AddRange(design.ForeignKeys.Where(k => k.OriginalName is null));
        return (drop, create);
    }

    private static bool PrimaryKeyChanged(TableDesign design, TableDesign original, Dictionary<string, ColumnDesign> byOriginal, HashSet<string> retyped)
    {
        List<string> before = original.PrimaryKeyColumns.Select(c => c.Name).ToList();
        List<string> after = design.PrimaryKeyColumns.Select(c => c.Name).ToList();
        if (before.Count == 0 && after.Count == 0)
        {
            return false;
        }

        bool nameChanged = !string.IsNullOrWhiteSpace(design.PrimaryKeyName)
                           && !string.Equals(design.PrimaryKeyName, original.PrimaryKeyName ?? string.Empty, StringComparison.OrdinalIgnoreCase)
                           && before.Count > 0;
        return nameChanged || !SameColumns(before, after, byOriginal) || before.Any(retyped.Contains);
    }

    private static bool SameColumns(List<string> before, List<string> after, Dictionary<string, ColumnDesign> byOriginal)
    {
        if (before.Count != after.Count)
        {
            return false;
        }

        for (int i = 0; i < before.Count; i++)
        {
            if (!byOriginal.TryGetValue(before[i], out ColumnDesign? current) || !string.Equals(current.Name, after[i], StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        return true;
    }

    private static void AddDescriptions(TableDesign design, TableDesign? original, List<string> statements)
    {
        if (Differs(design.Description, original?.Description))
        {
            statements.Add(SqlText.Comment(design.Name, null, design.Description));
        }

        foreach (ColumnDesign column in design.Columns)
        {
            ColumnDesign? before = column.OriginalName is null ? null : original?.Columns.FirstOrDefault(c => string.Equals(c.Name, column.OriginalName, StringComparison.OrdinalIgnoreCase));
            if (Differs(column.Description, before?.Description))
            {
                statements.Add(SqlText.Comment(design.Name, column.Name, column.Description));
            }
        }
    }

    private static bool Differs(string? after, string? before) => !string.Equals(after ?? string.Empty, before ?? string.Empty, StringComparison.Ordinal);

    private static string PrimaryKeyName(TableDesign design, TableDesign? fallback = null) =>
        !string.IsNullOrWhiteSpace(design.PrimaryKeyName) ? design.PrimaryKeyName
        : !string.IsNullOrWhiteSpace(fallback?.PrimaryKeyName) ? fallback.PrimaryKeyName
        : design.DefaultPrimaryKeyName;

    private static string RenameSql(string table, string from, string to) =>
        $"ALTER TABLE {SqlText.Quote(table)} RENAME COLUMN {SqlText.Quote(from)} TO {SqlText.Quote(to)}";

    private static string CreateIndexSql(string table, IndexDesign index) =>
        $"CREATE {(index.IsUnique ? "UNIQUE " : string.Empty)}INDEX {SqlText.Quote(index.Name)} ON {SqlText.Quote(table)} ({SqlText.Names(index.Columns)})";

    private static string ForeignKeySql(ForeignKeyDesign key) =>
        $"CONSTRAINT {SqlText.Quote(key.Name)} FOREIGN KEY ({SqlText.Names(key.Columns)}) REFERENCES {SqlText.Quote(key.ParentTable)} ({SqlText.Names(key.ParentColumns)})"
        + SqlText.RuleText("DELETE", key.DeleteRule) + SqlText.RuleText("UPDATE", key.UpdateRule);

    private static string ColumnSql(ColumnDesign column)
    {
        StringBuilder text = new StringBuilder(SqlText.Quote(column.Name)).Append(' ').Append(column.TypeText());
        if (column.Identity)
        {
            text.Append(System.Globalization.CultureInfo.InvariantCulture, $" IDENTITY({column.Seed}, {column.Step})");
        }

        text.Append(column.AllowNull ? " NULL" : " NOT NULL");
        if (!column.Identity && DefaultLiteral(column) is { } literal)
        {
            text.Append(" DEFAULT ").Append(literal);
        }

        return text.ToString();
    }

    private static string? DefaultLiteral(ColumnDesign column) =>
        DefaultValueText.TryFormat(column.Type, column.Default, out string? literal, out string? error)
            ? literal
            : throw new InvalidOperationException($"The default of column '{column.Name}' is not valid: {error}");
    #endregion
}
