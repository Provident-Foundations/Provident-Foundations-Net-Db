namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// One <c>column = value</c> of an UPDATE's SET.
/// </summary>
/// <param name="Column">The column's name.</param>
/// <param name="Value">The new value, or null for DEFAULT.</param>
internal sealed record Assignment(string Column, SqlExpression? Value);
