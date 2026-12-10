namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// expr BETWEEN low AND high, which includes both bounds. NOT BETWEEN is a NOT around it.
/// </summary>
/// <param name="Line">The line on which BETWEEN is written.</param>
/// <param name="Value">The value tested.</param>
/// <param name="Low">The lower bound.</param>
/// <param name="High">The upper bound.</param>
internal sealed record BetweenExpression(int Line, SqlExpression Value, SqlExpression Low, SqlExpression High) : SqlExpression(Line)
{
    /// <inheritdoc/>
    public override IEnumerable<SqlExpression> Children => [Value, Low, High];

    /// <inheritdoc/>
    public override T Accept<T>(IExpressionVisitor<T> visitor) => visitor.Visit(this);
}
