namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// expr IS [NOT] NULL, which is never unknown.
/// </summary>
/// <param name="Line">The line on which IS is written.</param>
/// <param name="Operand">The value tested.</param>
/// <param name="Negated">True for IS NOT NULL.</param>
internal sealed record IsNullExpression(int Line, SqlExpression Operand, bool Negated) : SqlExpression(Line)
{
    /// <inheritdoc/>
    public override IEnumerable<SqlExpression> Children => [Operand];

    /// <inheritdoc/>
    public override T Accept<T>(IExpressionVisitor<T> visitor) => visitor.Visit(this);
}
