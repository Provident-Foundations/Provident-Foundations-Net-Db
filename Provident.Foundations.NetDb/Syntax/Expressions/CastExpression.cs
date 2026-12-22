namespace Provident.Foundations.NetDb.Syntax.Expressions;

/// <summary>
/// Represents a SQL expression that converts a value to a specified type.
/// </summary>
/// <remarks>
/// The parser uses this node for <c>CAST(expr AS type)</c>,
/// <c>CONVERT(type, expr [, style])</c>, and <c>expr::type</c>. The target type is
/// stored separately from the operand, which is exposed for tree traversal. A visitor
/// compiles the conversion for evaluation.
/// </remarks>
/// <param name="Line">The line on which the conversion starts.</param>
/// <param name="Operand">The value to convert.</param>
/// <param name="Type">The type to convert to.</param>
internal sealed record CastExpression(int Line, SqlExpression Operand, ColumnType Type) : SqlExpression(Line)
{
    /// <inheritdoc/>
    public override IEnumerable<SqlExpression> GetChildren()
    {
        return [Operand];
    }

    /// <inheritdoc/>
    public override T Accept<T>(IExpressionVisitor<T> visitor) => visitor.Visit(this);
}
