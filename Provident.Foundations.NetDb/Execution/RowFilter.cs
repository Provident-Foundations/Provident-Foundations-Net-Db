using System.Data;
using Provident.Foundations.NetDb.Evaluation;
using Provident.Foundations.NetDb.Schema;

namespace Provident.Foundations.NetDb.Execution;

/// <summary>
/// Picks out the rows a WHERE condition holds for.
/// </summary>
internal static class RowFilter
{
    /// <summary>
    /// Lists the live rows for which a condition holds, before any of them change.
    /// </summary>
    /// <param name="table">The table.</param>
    /// <param name="where">The compiled condition, or null for every row.</param>
    /// <param name="cancellationToken">Cancels the row scan.</param>
    /// <param name="candidates">The index candidates, or null to scan the table.</param>
    /// <returns>
    /// The rows, in table order.
    /// </returns>
    public static List<DataRow> Matching(DataTable table, Evaluator? where, CancellationToken cancellationToken = default,
        IReadOnlyList<DataRow>? candidates = null)
    {
        DataRow[] one = new DataRow[1];
        IEnumerable<DataRow> source = candidates ?? table.LiveRows();
        return source.Where(row =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            one[0] = row;
            return where is null || SqlValues.IsTrue(where(one));
        }).ToList();
    }
}
