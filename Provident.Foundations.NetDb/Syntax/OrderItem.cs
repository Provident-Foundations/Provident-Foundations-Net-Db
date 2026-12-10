namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// A sort key of ORDER BY.
/// </summary>
/// <remarks>
/// A whole number stands for that position in the select list, and a bare name or 'text' for the
/// item of that name, if there is one; that is settled when the statement runs.
/// </remarks>
/// <param name="Value">The value to sort by.</param>
/// <param name="Descending">True for DESC.</param>
/// <param name="NullsFirst">True when NULLs come first: NULLS FIRST, or ascending without NULLS LAST.</param>
internal sealed record OrderItem(SqlExpression Value, bool Descending, bool NullsFirst);
