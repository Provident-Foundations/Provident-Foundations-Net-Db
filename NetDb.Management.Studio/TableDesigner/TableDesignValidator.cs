namespace NetDb.Management.Studio.TableDesigner;

/// <summary>
/// Checks a table design for mistakes before it is saved.
/// </summary>
public static class TableDesignValidator
{
    #region Public Methods / Functions
    /// <summary>
    /// Finds the problems in a design.
    /// </summary>
    /// <param name="design">The design.</param>
    /// <param name="otherTables">
    /// The other tables in the database, each with its column names. The table being designed is not included,
    /// under either its saved or its new name.
    /// </param>
    /// <returns>The problems, errors first; empty when the design can be saved.</returns>
    public static IReadOnlyList<DesignIssue> Validate(TableDesign design, IReadOnlyDictionary<string, IReadOnlyList<string>> otherTables)
    {
        var issues = new List<DesignIssue>();
        CheckTable(design, otherTables, issues);
        CheckColumns(design, issues);
        CheckIndexes(design, issues);
        CheckForeignKeys(design, otherTables, issues);
        return [.. issues.OrderBy(i => i.Severity)];
    }

    /// <summary>
    /// Tells whether a design has any errors.
    /// </summary>
    /// <param name="issues">The problems found by <see cref="Validate"/>.</param>
    /// <returns>True when at least one is an error.</returns>
    public static bool HasErrors(IEnumerable<DesignIssue> issues) => issues.Any(i => i.Severity == IssueSeverity.Error);
    #endregion

    #region Private Methods / Functions
    private static void CheckTable(TableDesign design, IReadOnlyDictionary<string, IReadOnlyList<string>> otherTables, List<DesignIssue> issues)
    {
        if (string.IsNullOrWhiteSpace(design.Name))
        {
            issues.Add(new DesignIssue(IssueSeverity.Error, design, nameof(TableDesign.Name), "The table needs a name."));
        }
        else if (otherTables.Keys.Any(n => n.Equals(design.Name.Trim(), StringComparison.OrdinalIgnoreCase)))
        {
            issues.Add(new DesignIssue(IssueSeverity.Error, design, nameof(TableDesign.Name), $"A table named '{design.Name}' already exists."));
        }

        if (design.Columns.Count == 0)
        {
            issues.Add(new DesignIssue(IssueSeverity.Error, design, null, "The table needs at least one column."));
        }
    }

    private static void CheckColumns(TableDesign design, List<DesignIssue> issues)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        ColumnDesign? firstIdentity = null;
        foreach (ColumnDesign column in design.Columns)
        {
            if (string.IsNullOrWhiteSpace(column.Name))
            {
                issues.Add(new DesignIssue(IssueSeverity.Error, column, nameof(ColumnDesign.Name), "Every column needs a name."));
            }
            else if (!seen.Add(column.Name.Trim()))
            {
                issues.Add(new DesignIssue(IssueSeverity.Error, column, nameof(ColumnDesign.Name), $"The name '{column.Name}' is used by more than one column."));
            }

            if (column.Type.HasLength && column.Length is 0 or < -1)
            {
                issues.Add(new DesignIssue(IssueSeverity.Error, column, nameof(ColumnDesign.Length), "The length must be at least 1, or MAX for no limit."));
            }

            if (column.Identity)
            {
                CheckIdentity(design, column, ref firstIdentity, issues);
            }
            else if (!DefaultValueText.TryFormat(column.Type, column.Default, out _, out string? error))
            {
                issues.Add(new DesignIssue(IssueSeverity.Error, column, nameof(ColumnDesign.Default), error!));
            }

            if (column.IsPrimaryKey && column.AllowNull)
            {
                issues.Add(new DesignIssue(IssueSeverity.Error, column, nameof(ColumnDesign.AllowNull), "A primary key column cannot allow nulls."));
            }

            CheckSavedColumn(design, column, issues);
        }
    }

    private static void CheckIdentity(TableDesign design, ColumnDesign column, ref ColumnDesign? firstIdentity, List<DesignIssue> issues)
    {
        if (!column.Type.IsInteger)
        {
            issues.Add(new DesignIssue(IssueSeverity.Error, column, nameof(ColumnDesign.Identity), "Only whole-number columns can be an identity."));
        }

        if (firstIdentity is not null)
        {
            issues.Add(new DesignIssue(IssueSeverity.Error, column, nameof(ColumnDesign.Identity), $"A table can have only one identity column, and '{firstIdentity.Name}' is one."));
        }

        firstIdentity ??= column;
        if (column.Step == 0)
        {
            issues.Add(new DesignIssue(IssueSeverity.Error, column, nameof(ColumnDesign.Step), "The identity step cannot be 0."));
        }

        if (column.AllowNull)
        {
            issues.Add(new DesignIssue(IssueSeverity.Error, column, nameof(ColumnDesign.AllowNull), "An identity column cannot allow nulls."));
        }
    }

    private static void CheckSavedColumn(TableDesign design, ColumnDesign column, List<DesignIssue> issues)
    {
        ColumnDesign? saved = column.OriginalName is null ? null : design.Original?.Columns.FirstOrDefault(c => c.Name == column.OriginalName);
        if (saved is null)
        {
            return;
        }

        if (saved.Identity != column.Identity || (column.Identity && (saved.Seed != column.Seed || saved.Step != column.Step)))
        {
            issues.Add(new DesignIssue(IssueSeverity.Error, column, nameof(ColumnDesign.Identity),
                $"The identity settings of the saved column '{saved.Name}' cannot be changed. Add a new column instead."));
        }

        if (saved.Identity && column.Identity && saved.Type.ClrType != column.Type.ClrType)
        {
            issues.Add(new DesignIssue(IssueSeverity.Error, column, nameof(ColumnDesign.Type), "An identity column cannot change type."));
        }
    }

    private static void CheckIndexes(TableDesign design, List<DesignIssue> issues)
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            string.IsNullOrWhiteSpace(design.PrimaryKeyName) ? design.DefaultPrimaryKeyName : design.PrimaryKeyName,
        };
        foreach (IndexDesign index in design.Indexes)
        {
            if (string.IsNullOrWhiteSpace(index.Name))
            {
                issues.Add(new DesignIssue(IssueSeverity.Error, index, nameof(IndexDesign.Name), "Every index needs a name."));
            }
            else if (!names.Add(index.Name.Trim()))
            {
                issues.Add(new DesignIssue(IssueSeverity.Error, index, nameof(IndexDesign.Name), $"The name '{index.Name}' is used by more than one key or index."));
            }

            CheckColumnList(design, index, index.Columns, $"Index '{index.Name}'", issues);
        }

        foreach (ForeignKeyDesign key in design.ForeignKeys)
        {
            if (!string.IsNullOrWhiteSpace(key.Name) && !names.Add(key.Name.Trim()))
            {
                issues.Add(new DesignIssue(IssueSeverity.Error, key, nameof(ForeignKeyDesign.Name), $"The name '{key.Name}' is used by more than one key or index."));
            }
        }
    }

    private static void CheckForeignKeys(TableDesign design, IReadOnlyDictionary<string, IReadOnlyList<string>> otherTables, List<DesignIssue> issues)
    {
        foreach (ForeignKeyDesign key in design.ForeignKeys)
        {
            if (string.IsNullOrWhiteSpace(key.Name))
            {
                issues.Add(new DesignIssue(IssueSeverity.Error, key, nameof(ForeignKeyDesign.Name), "Every relationship needs a name."));
            }

            CheckColumnList(design, key, key.Columns, $"Relationship '{key.Name}'", issues);
            IReadOnlyList<string>? parentColumns = ParentColumns(design, otherTables, key.ParentTable);
            if (parentColumns is null)
            {
                issues.Add(new DesignIssue(IssueSeverity.Error, key, nameof(ForeignKeyDesign.ParentTable), $"Relationship '{key.Name}' refers to table '{key.ParentTable}', which does not exist."));
                continue;
            }

            if (key.ParentColumns.Count != key.Columns.Count)
            {
                issues.Add(new DesignIssue(IssueSeverity.Error, key, nameof(ForeignKeyDesign.ParentColumns),
                    $"Relationship '{key.Name}' needs as many parent columns as it has columns."));
            }

            foreach (string column in key.ParentColumns.Where(c => !parentColumns.Contains(c, StringComparer.OrdinalIgnoreCase)))
            {
                issues.Add(new DesignIssue(IssueSeverity.Error, key, nameof(ForeignKeyDesign.ParentColumns), $"Table '{key.ParentTable}' has no column '{column}'."));
            }
        }
    }

    private static void CheckColumnList(TableDesign design, object target, List<string> columns, string owner, List<DesignIssue> issues)
    {
        if (columns.Count == 0)
        {
            issues.Add(new DesignIssue(IssueSeverity.Error, target, "Columns", $"{owner} needs at least one column."));
        }

        foreach (string column in columns.Where(c => design.FindColumn(c) is null))
        {
            issues.Add(new DesignIssue(IssueSeverity.Error, target, "Columns", $"{owner} uses column '{column}', which does not exist."));
        }

        if (columns.Distinct(StringComparer.OrdinalIgnoreCase).Count() != columns.Count)
        {
            issues.Add(new DesignIssue(IssueSeverity.Error, target, "Columns", $"{owner} uses a column more than once."));
        }
    }

    private static IReadOnlyList<string>? ParentColumns(TableDesign design, IReadOnlyDictionary<string, IReadOnlyList<string>> otherTables, string parent)
    {
        if (parent.Equals(design.Name, StringComparison.OrdinalIgnoreCase))
        {
            return design.Columns.Select(c => c.Name).ToList();
        }

        return otherTables.FirstOrDefault(t => t.Key.Equals(parent, StringComparison.OrdinalIgnoreCase)).Value;
    }
    #endregion
}
