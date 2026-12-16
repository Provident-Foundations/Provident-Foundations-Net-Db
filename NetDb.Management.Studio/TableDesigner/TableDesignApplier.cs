using System.Data;
using Provident.Foundations.NetDb;

namespace NetDb.Management.Studio.TableDesigner;

/// <summary>
/// A consequence of saving a design that the user should know about first.
/// </summary>
/// <param name="IsBlocking">True when the save is certain to fail, so it should not be attempted.</param>
/// <param name="Message">What will happen, in a sentence.</param>
public sealed record DesignImpact(bool IsBlocking, string Message);

/// <summary>
/// Saves a table design to a database, and reports what saving will do to the rows already there.
/// </summary>
public static class TableDesignApplier
{
    #region Public Methods / Functions
    /// <summary>
    /// Creates the table, or changes the saved table to match the design, all or nothing.
    /// </summary>
    /// <param name="database">The database.</param>
    /// <param name="design">The design; it must pass <see cref="TableDesignValidator"/>.</param>
    /// <returns>True when something was saved; false when a saved table had no changes.</returns>
    /// <exception cref="InvalidOperationException">The engine refused a change; nothing was saved.</exception>
    /// <exception cref="FormatException">The script was malformed.</exception>
    public static bool Apply(Database database, TableDesign design)
    {
        string script = TableDesignScriptBuilder.Build(design);
        if (script.Length == 0)
        {
            return false;
        }

        database.Execute(script);
        return true;
    }

    /// <summary>
    /// Works out what saving a changed table will do to its rows.
    /// </summary>
    /// <param name="database">The database.</param>
    /// <param name="design">The design.</param>
    /// <returns>The consequences; empty for a new table or one with no rows to affect.</returns>
    public static IReadOnlyList<DesignImpact> Analyze(Database database, TableDesign design)
    {
        if (design.Original is not { } original)
        {
            return [];
        }

        return database.Read(() =>
        {
            DataTable table = database.Table(original.Name);
            List<DataRow> rows = table.Rows.Cast<DataRow>().Where(r => r.RowState != DataRowState.Deleted).ToList();
            var impacts = new List<DesignImpact>();
            if (rows.Count == 0)
            {
                return impacts;
            }

            Dictionary<string, ColumnDesign> byOriginal = design.Columns.Where(c => c.OriginalName is not null)
                .ToDictionary(c => c.OriginalName!, StringComparer.OrdinalIgnoreCase);
            foreach (ColumnDesign old in original.Columns)
            {
                if (!byOriginal.TryGetValue(old.Name, out ColumnDesign? column))
                {
                    impacts.Add(new DesignImpact(false, $"Column '{old.Name}' will be deleted, and the values in its {Plural(rows.Count, "row")} will be lost."));
                    continue;
                }

                AnalyzeColumn(table, rows, old, column, impacts);
            }

            foreach (ColumnDesign added in design.Columns.Where(c => c.OriginalName is null))
            {
                if (!added.AllowNull && !added.Identity && string.IsNullOrEmpty(added.Default))
                {
                    impacts.Add(new DesignImpact(true,
                        $"Column '{added.Name}' cannot be added as required without a default value, because the table already has {Plural(rows.Count, "row")}."));
                }
            }

            return impacts;
        });
    }
    #endregion

    #region Private Methods / Functions
    private static void AnalyzeColumn(DataTable table, List<DataRow> rows, ColumnDesign old, ColumnDesign column, List<DesignImpact> impacts)
    {
        DataColumn data = table.Columns[old.Name]!;
        if (column.IsRetypedFrom(old))
        {
            impacts.Add(new DesignImpact(false,
                $"The values of '{old.Name}' in {Plural(rows.Count, "row")} will be converted from {old.Type.SqlName} to {column.Type.SqlName}."));
        }
        else if (column.Type.HasLength && column.Length >= 0 && (old.Length < 0 || column.Length < old.Length))
        {
            int tooLong = rows.Count(r => r[data] is string s && s.Length > column.Length);
            if (tooLong > 0)
            {
                impacts.Add(new DesignImpact(true, $"{Plural(tooLong, "value")} in '{old.Name}' {(tooLong == 1 ? "is" : "are")} longer than {column.Length} characters."));
            }
        }

        if (old.AllowNull && !column.AllowNull)
        {
            int nulls = rows.Count(r => r.IsNull(data));
            if (nulls > 0)
            {
                impacts.Add(new DesignImpact(true, $"'{old.Name}' cannot be required, because {Plural(nulls, "row")} {(nulls == 1 ? "has" : "have")} no value for it."));
            }
        }
    }

    private static string Plural(int count, string noun) => count == 1 ? $"1 {noun}" : $"{count:N0} {noun}s";
    #endregion
}
