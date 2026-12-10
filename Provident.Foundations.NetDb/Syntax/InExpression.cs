namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// expr IN ( item, ... ). NOT IN is a NOT around it.
/// </summary>
/// <param name="Line">The line on which IN is written.</param>
/// <param name="Value">The value sought.</param>
/// <param name="Items">The list, at least one item.</param>
internal sealed record InExpression(int Line, SqlExpression Value, IReadOnlyList<SqlExpression> Items) : SqlExpression(Line)
{
    /// <inheritdoc/>
    public override IEnumerable<SqlExpression> Children => Items.Prepend(Value);

    /// <inheritdoc/>
    public override T Accept<T>(IExpressionVisitor<T> visitor) => visitor.Visit(this);
}
