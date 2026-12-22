namespace Provident.Foundations.NetDb.Syntax.Expressions;

/// <summary>
/// Represents a SQL <c>BETWEEN</c> predicate that tests a value against inclusive bounds.
/// </summary>
/// <remarks>
/// For example, <c>price BETWEEN 10 AND 20</c> compares the value with both bounds.
/// The parser represents <c>NOT BETWEEN</c> by wrapping this node in a logical
/// <see cref="UnaryExpression"/>. Visitors compile the predicate, and
/// <see cref="GetChildren()"/> exposes its value and bounds for traversal.
/// </remarks>
/// <param name="Line">The line on which BETWEEN is written.</param>
/// <param name="Value">The value tested.</param>
/// <param name="Low">The lower bound.</param>
/// <param name="High">The upper bound.</param>
internal sealed record BetweenExpression(int Line, SqlExpression Value, SqlExpression Low, SqlExpression High) : SqlExpression(Line)
{
    /// <inheritdoc/>
    public override IEnumerable<SqlExpression> GetChildren()
    {
        return [Value, Low, High];
    }

    /// <inheritdoc/>
    public override T Accept<T>(IExpressionVisitor<T> visitor) => visitor.Visit(this);
}
