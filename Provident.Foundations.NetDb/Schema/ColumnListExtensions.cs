using System.Data;

namespace Provident.Foundations.NetDb.Schema;

/// <summary>
/// Provides methods and functions to compare columns and names lists of columns, as keys hold them.
/// </summary>
internal static class ColumnListExtensions
{
    /// <summary>
    /// Indicates whether two column lists hold the same columns, in any order.
    /// </summary>
    /// <param name="left">One list.</param>
    /// <param name="right">The other.</param>
    /// <returns>
    /// <b>true</b> if the columns match; otherwise, <b>false</b>.
    /// </returns>
    public static bool SameAs(this DataColumn[] left, DataColumn[] right)
        => left.Length == right.Length && !left.Except(right).Any();

    /// <summary>
    /// Joins column names for messages.
    /// </summary>
    /// <param name="columns">The columns.</param>
    /// <returns>
    /// A string containing the names, comma-separated.
    /// </returns>
    public static string Names(this DataColumn[] columns) => string.Join(", ", columns.Select(c => c.ColumnName));
}
