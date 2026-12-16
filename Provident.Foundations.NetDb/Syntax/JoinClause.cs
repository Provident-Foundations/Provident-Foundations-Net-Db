namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// A table that a SELECT joins to the tables before it.
/// </summary>
/// <param name="Kind">The kind of join.</param>
/// <param name="Table">The name of the table joined.</param>
/// <param name="Alias">The table's alias, or null.</param>
/// <param name="On">The condition that pairs the rows.</param>
internal sealed record JoinClause(JoinKind Kind, string Table, string? Alias, SqlExpression On);

/// <summary>
/// The kinds of join that are supported.
/// </summary>
internal enum JoinKind
{
    /// <summary>
    /// Keeps only the pairs of rows that meet the condition.
    /// </summary>
    Inner,

    /// <summary>
    /// Keeps every row of the tables before, with NULLs where no row meets the condition.
    /// </summary>
    Left,
}
