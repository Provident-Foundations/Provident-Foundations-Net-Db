namespace Provident.Foundations.NetDb.Syntax.Expressions;

/// <summary>
/// Represents a SQL <c>IS NULL</c> or <c>IS NOT NULL</c> predicate.
/// </summary>
/// <remarks>
/// The predicate tests whether its operand is SQL <c>NULL</c>, as in
/// <c>name IS NOT NULL</c>, and its result is never unknown. The negation flag selects
/// the form; a visitor compiles the test and <see cref="GetChildren()"/> exposes its operand.
/// </remarks>
/// <param name="Line">The line on which IS is written.</param>
/// <param name="Operand">The value tested.</param>
/// <param name="Negated">True for IS NOT NULL.</param>
internal sealed record IsNullExpression(int Line, SqlExpression Operand, bool Negated) : SqlExpression(Line)
{
    /// <inheritdoc/>
    public override IEnumerable<SqlExpression> GetChildren()
    {
        return [Operand];
    }

    /// <inheritdoc/>
    public override T Accept<T>(IExpressionVisitor<T> visitor) => visitor.Visit(this);
}
