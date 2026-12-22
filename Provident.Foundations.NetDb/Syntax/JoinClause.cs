using Provident.Foundations.NetDb.Syntax.Expressions;
using Provident.Foundations.NetDb.Syntax.Statements;

namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// Represents a joined table or subquery in a <c>SELECT</c> statement.
/// </summary>
/// <remarks>
/// The clause describes the source, join kind, optional alias, and condition used to
/// pair rows with the preceding sources, for example <c>JOIN b ON a.id = b.id</c>.
/// The query parser builds it for the statement's ordered join list.
/// </remarks>
/// <param name="Kind">The kind of join.</param>
/// <param name="Table">The name of the table joined, or null when <paramref name="Subquery"/> is joined.</param>
/// <param name="Subquery">The SELECT whose rows are joined, as in <c>JOIN (SELECT ...) alias</c>, or null when a table is joined.</param>
/// <param name="Alias">The table's alias, or null.</param>
/// <param name="On">The condition that pairs the rows.</param>
internal sealed record JoinClause(JoinKind Kind, string? Table, SelectStatement? Subquery, string? Alias, SqlExpression On);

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
