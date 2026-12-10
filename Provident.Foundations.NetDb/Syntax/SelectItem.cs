namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// An item of a select, OUTPUT or RETURNING list.
/// </summary>
/// <param name="Value">The value; a <see cref="ColumnReference"/> named <c>*</c> for <c>*</c> and <c>t.*</c>.</param>
/// <param name="Alias">The item's name as written after it, or null.</param>
internal sealed record SelectItem(SqlExpression Value, string? Alias);
