namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// EXISTS ( SELECT ... ), which is never unknown. NOT EXISTS is a NOT around it.
/// </summary>
/// <remarks>
/// The subquery may name columns of the statement that holds it.
/// </remarks>
/// <param name="Line">The line on which EXISTS is written.</param>
/// <param name="Query">The subquery.</param>
internal sealed record ExistsExpression(int Line, SelectStatement Query) : SqlExpression(Line)
{
    /// <inheritdoc/>
    public override T Accept<T>(IExpressionVisitor<T> visitor) => visitor.Visit(this);
}
