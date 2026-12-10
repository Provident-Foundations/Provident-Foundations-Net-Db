namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// A conversion: CAST ( expr AS type ), CONVERT ( type, expr [, style] ) or <c>expr::type</c>.
/// </summary>
/// <param name="Line">The line on which the conversion starts.</param>
/// <param name="Operand">The value to convert.</param>
/// <param name="Type">The type to convert to.</param>
internal sealed record CastExpression(int Line, SqlExpression Operand, ColumnType Type) : SqlExpression(Line)
{
    /// <inheritdoc/>
    public override IEnumerable<SqlExpression> Children => [Operand];

    /// <inheritdoc/>
    public override T Accept<T>(IExpressionVisitor<T> visitor) => visitor.Visit(this);
}
