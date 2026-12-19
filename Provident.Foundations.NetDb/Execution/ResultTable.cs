using System.Data;
using System.Globalization;
using Provident.Foundations.NetDb.Evaluation;

namespace Provident.Foundations.NetDb.Execution;

/// <summary>
/// Builds the tables that queries return, which belong to the caller and not to the database.
/// </summary>
internal static class ResultTable
{
    /// <summary>
    /// Makes a new table of results.
    /// </summary>
    /// <remarks>
    /// A plain column keeps its type. A computed column has the type of its values, or
    /// <see cref="object"/> when they differ or are all NULL. Unnamed columns are Column1, Column2
    /// and so on; a repeated name gets a number.
    /// </remarks>
    /// <param name="name">The table's name.</param>
    /// <param name="columns">The columns.</param>
    /// <param name="rows">The values, one array per row.</param>
    /// <returns>
    /// The table, every row unchanged.
    /// </returns>
    public static DataTable Build(string name, IReadOnlyList<CompiledColumn> columns, List<object?[]> rows)
    {
        DataTable result = new DataTable(name) { Locale = CultureInfo.InvariantCulture };
        for (int k = 0; k < columns.Count; k++)
        {
            int i = k;
            Type type = columns[i].Type ?? (rows.Select(row => row[i]?.GetType()).OfType<Type>().Distinct().ToList() is [Type only] ? only : typeof(object));
            string baseName = columns[i].Name ?? $"Column{i + 1}", column = baseName;
            for (int n = 2; result.Columns.Contains(column); n++)
            {
                column = $"{baseName}{n}";
            }

            result.Columns.Add(column, type);
        }
        foreach (object?[] row in rows)
        {
            result.Rows.Add(row.Select(value => value ?? DBNull.Value).ToArray());
        }

        result.AcceptChanges();
        return result;
    }
}
