using Provident.Foundations.NetDb.Syntax.Expressions;

namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// Represents a literal value written directly in a SQL script.
/// </summary>
/// <remarks>
/// The parser uses this leaf expression for numbers, strings, booleans, and SQL
/// <c>NULL</c>, for example <c>42</c> or <c>'text'</c>. A visitor uses the stored
/// value when compiling the expression; it has no child expressions.
/// </remarks>
/// <param name="Line">The line on which it is written.</param>
/// <param name="Value">The value: a number, a string, a boolean, or null for NULL.</param>
internal sealed record Literal(int Line, object? Value) : SqlExpression(Line)
{
    /// <inheritdoc/>
    public override T Accept<T>(IExpressionVisitor<T> visitor) => visitor.Visit(this);
}
