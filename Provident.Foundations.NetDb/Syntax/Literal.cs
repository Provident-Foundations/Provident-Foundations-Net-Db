namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// A value written into the script: a number, 'text', NULL, TRUE or FALSE.
/// </summary>
/// <param name="Line">The line on which it is written.</param>
/// <param name="Value">The value: a number, a string, a boolean, or null for NULL.</param>
internal sealed record Literal(int Line, object? Value) : SqlExpression(Line)
{
    /// <inheritdoc/>
    public override T Accept<T>(IExpressionVisitor<T> visitor) => visitor.Visit(this);
}
