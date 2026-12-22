using Provident.Foundations.NetDb.Syntax.Expressions;

namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// Represents one sort key in a SQL <c>ORDER BY</c> list.
/// </summary>
/// <remarks>
/// The query parser records the expression, direction, and null placement for sorting,
/// for example <c>price DESC NULLS LAST</c>.
/// A whole number stands for that position in the select list, and a bare name or 'text' for the
/// item of that name, if there is one; that is settled when the statement runs.
/// </remarks>
/// <param name="Value">The value to sort by.</param>
/// <param name="Descending">True for DESC.</param>
/// <param name="NullsFirst">True when NULLs come first: NULLS FIRST, or ascending without NULLS LAST.</param>
internal sealed record OrderItem(SqlExpression Value, bool Descending, bool NullsFirst);
