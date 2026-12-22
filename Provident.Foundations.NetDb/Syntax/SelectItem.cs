using Provident.Foundations.NetDb.Syntax.Expressions;

namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// Represents an item in a <c>SELECT</c>, <c>OUTPUT</c>, or <c>RETURNING</c> list.
/// </summary>
/// <remarks>
/// The node pairs an expression with an optional alias, as in <c>price AS cost</c>.
/// Wildcards are represented by a <see cref="ColumnReference"/> and expanded when
/// the projection is processed.
/// </remarks>
/// <param name="Value">The value; a <see cref="ColumnReference"/> named <c>*</c> for <c>*</c> and <c>t.*</c>.</param>
/// <param name="Alias">The item's name as written after it, or null.</param>
internal sealed record SelectItem(SqlExpression Value, string? Alias);
