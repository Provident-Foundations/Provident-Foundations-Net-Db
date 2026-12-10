namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// NOT, or a minus sign.
/// </summary>
/// <param name="Line">The line on which the operator is written.</param>
/// <param name="Operator">The operator.</param>
/// <param name="Operand">Its operand.</param>
internal sealed record UnaryExpression(int Line, UnaryOperator Operator, SqlExpression Operand) : SqlExpression(Line)
{
    /// <inheritdoc/>
    public override IEnumerable<SqlExpression> Children => [Operand];

    /// <inheritdoc/>
    public override T Accept<T>(IExpressionVisitor<T> visitor) => visitor.Visit(this);
}
