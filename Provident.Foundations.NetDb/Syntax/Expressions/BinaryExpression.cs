namespace Provident.Foundations.NetDb.Syntax.Expressions;

/// <summary>
/// Represents a SQL operator applied to a left and a right expression.
/// </summary>
/// <remarks>
/// The parser uses this node for logical, comparison, and arithmetic operations, such as
/// <c>active AND enabled</c>, <c>price &gt; 10</c>, and <c>price + 1</c>.
/// A visitor determines how to process the operation; <see cref="GetChildren()"/>
/// exposes both operands in order for tree traversal.
/// </remarks>
/// <param name="Line">The line on which the operator is written.</param>
/// <param name="Operator">The operator.</param>
/// <param name="Left">The left operand.</param>
/// <param name="Right">The right operand.</param>
internal sealed record BinaryExpression(int Line, BinaryOperator Operator, SqlExpression Left, SqlExpression Right) : SqlExpression(Line)
{
    /// <inheritdoc/>
    public override IEnumerable<SqlExpression> GetChildren()
    {
        return [Left, Right];
    }

    /// <inheritdoc/>
    public override T Accept<T>(IExpressionVisitor<T> visitor) => visitor.Visit(this);
}
