using System.Data;

namespace Provident.Foundations.NetDb.Execution;

/// <summary>
/// What running one statement produced.
/// </summary>
/// <param name="Rows">The number of rows it inserted, updated or deleted.</param>
/// <param name="Output">The rows it selected or returned (SELECT, OUTPUT, RETURNING), or null.</param>
internal readonly record struct StatementResult(int Rows, DataTable? Output)
{
    /// <summary>
    /// The result of a statement that neither changes nor returns rows.
    /// </summary>
    public static readonly StatementResult None = new(0, null);
}
