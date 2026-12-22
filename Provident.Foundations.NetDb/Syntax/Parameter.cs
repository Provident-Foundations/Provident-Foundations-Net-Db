using Provident.Foundations.NetDb.Syntax.Expressions;

namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// Represents a parameter reference in a SQL expression.
/// </summary>
/// <remarks>
/// The parser stores the name as written, such as <c>@id</c>, without embedding a value.
/// A caller supplies the value when the script runs, and a visitor compiles the reference
/// for evaluation. This expression has no children.
/// </remarks>
/// <param name="Line">The line on which it is written.</param>
/// <param name="Name">The name as written, with its leading @, : or $.</param>
internal sealed record Parameter(int Line, string Name) : SqlExpression(Line)
{
    /// <inheritdoc/>
    public override T Accept<T>(IExpressionVisitor<T> visitor) => visitor.Visit(this);
}
