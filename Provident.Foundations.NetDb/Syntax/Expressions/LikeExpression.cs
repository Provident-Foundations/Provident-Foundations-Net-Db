namespace Provident.Foundations.NetDb.Syntax.Expressions;

/// <summary>
/// Represents a SQL <c>LIKE</c> or <c>ILIKE</c> pattern-matching predicate.
/// </summary>
/// <remarks>
/// For example, <c>name LIKE 'A%'</c> tests text against a pattern. Both forms ignore
/// case here, and an optional escape expression changes how pattern characters are read.
/// <c>NOT LIKE</c> is represented by a surrounding <see cref="UnaryExpression"/>.
/// Visitors compile the predicate and can traverse its component expressions.
/// </remarks>
/// <param name="Line">The line on which LIKE is written.</param>
/// <param name="Value">The text tested.</param>
/// <param name="Pattern">The pattern: % for any run, _ for any character, [set] and [^set] for one of a set.</param>
/// <param name="Escape">The character that makes the next one literal, or null.</param>
internal sealed record LikeExpression(int Line, SqlExpression Value, SqlExpression Pattern, SqlExpression? Escape) : SqlExpression(Line)
{
    /// <inheritdoc/>
    public override IEnumerable<SqlExpression> GetChildren()
    {
        return Escape is null ? [Value, Pattern] : [Value, Pattern, Escape];
    }

    /// <inheritdoc/>
    public override T Accept<T>(IExpressionVisitor<T> visitor) => visitor.Visit(this);
}
