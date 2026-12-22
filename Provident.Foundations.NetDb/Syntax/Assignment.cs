using Provident.Foundations.NetDb.Syntax.Expressions;

namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// Represents one column assignment in an <c>UPDATE</c> statement's <c>SET</c> list.
/// </summary>
/// <remarks>
/// The parser retains the target column and the expression for its new value, for example
/// <c>price = price + 1</c>. A null expression represents the SQL <c>DEFAULT</c> keyword,
/// not a SQL null literal.
/// </remarks>
/// <param name="Column">The column's name.</param>
/// <param name="Value">The new value, or null for DEFAULT.</param>
internal sealed record Assignment(string Column, SqlExpression? Value);
