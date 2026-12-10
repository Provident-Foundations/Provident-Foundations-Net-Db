namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// A logical, comparison or arithmetic operator between two operands.
/// </summary>
/// <param name="Line">The line on which the operator is written.</param>
/// <param name="Operator">The operator.</param>
/// <param name="Left">The left operand.</param>
/// <param name="Right">The right operand.</param>
internal sealed record BinaryExpression(int Line, BinaryOperator Operator, SqlExpression Left, SqlExpression Right) : SqlExpression(Line)
{
    /// <inheritdoc/>
    public override IEnumerable<SqlExpression> Children => [Left, Right];

    /// <inheritdoc/>
    public override T Accept<T>(IExpressionVisitor<T> visitor) => visitor.Visit(this);
}
