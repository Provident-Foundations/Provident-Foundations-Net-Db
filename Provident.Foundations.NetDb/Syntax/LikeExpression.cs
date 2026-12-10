namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// expr LIKE pattern [ESCAPE escape], or ILIKE. Both ignore case here. NOT LIKE is a NOT around it.
/// </summary>
/// <param name="Line">The line on which LIKE is written.</param>
/// <param name="Value">The text tested.</param>
/// <param name="Pattern">The pattern: % for any run, _ for any character, [set] and [^set] for one of a set.</param>
/// <param name="Escape">The character that makes the next one literal, or null.</param>
internal sealed record LikeExpression(int Line, SqlExpression Value, SqlExpression Pattern, SqlExpression? Escape) : SqlExpression(Line)
{
    /// <inheritdoc/>
    public override IEnumerable<SqlExpression> Children => Escape is null ? [Value, Pattern] : [Value, Pattern, Escape];

    /// <inheritdoc/>
    public override T Accept<T>(IExpressionVisitor<T> visitor) => visitor.Visit(this);
}
