using Provident.Foundations.NetDb.Syntax.Enumerations;

namespace Provident.Foundations.NetDb.Syntax.Expressions;

/// <summary>
/// Represents a SQL expression that applies a unary operator to one operand.
/// </summary>
/// <remarks>
/// A unary operator is an operator that acts on a single operand, performing tasks such 
/// as negation, incrementing, decrementing, or logical/bitwise operations.
/// 
/// For example:
/// <code>
///     x++         or
///     x--         or
///     NOT(x)      or 
///     -(x)
///     
/// </code>
/// 
/// The parser creates this syntax-tree node for logical <c>NOT</c> and numeric
/// negation, such as <c>NOT active</c> and <c>-price</c>. It also uses a
/// <c>NOT</c> node to represent negated predicates such as <c>NOT BETWEEN</c>.
/// Unary plus does not create a node. Visitors use this node to process the
/// expression, including compiling it for evaluation; <see cref="GetChildren()"/>
/// exposes the operand for tree traversal.
/// </remarks>
/// <param name="Line">
/// An integer specifying the source line on which the operator occurs.</param>
/// <param name="Operator">
/// A <see cref="UnaryOperator"/> enumerated value specifying the logical or numeric 
/// operator to apply.
/// </param>
/// <param name="Operand">
/// A <see cref="SqlExpression"/> that contains the expression to which the operator 
/// is applied.
/// </param>
internal sealed record UnaryExpression(int Line, UnaryOperator Operator, SqlExpression Operand) : SqlExpression(Line)
{
    /// <inheritdoc/>
    public override IEnumerable<SqlExpression> GetChildren()
    {
        return new[] { Operand };
    }

    /// <inheritdoc/>
    public override T Accept<T>(IExpressionVisitor<T> visitor) => visitor.Visit(this);
}
