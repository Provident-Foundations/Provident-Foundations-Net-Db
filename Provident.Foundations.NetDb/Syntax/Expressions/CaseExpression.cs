namespace Provident.Foundations.NetDb.Syntax.Expressions;

/// <summary>
/// Represents a SQL <c>CASE</c> expression that selects a result from ordered branches.
/// </summary>
/// <remarks>
/// The node supports both simple and searched forms, such as
/// <c>CASE WHEN active THEN 'yes' ELSE 'no' END</c>. If no branch matches and no
/// <c>ELSE</c> is supplied, the result is SQL <c>NULL</c>. Visitors process the
/// expression, while <see cref="GetChildren()"/> exposes its component expressions.
/// </remarks>
/// <param name="Line">The line on which CASE is written.</param>
/// <param name="Operand">
/// The value each WHEN is compared with, or null when each WHEN is a condition of its own.
/// </param>
/// <param name="Arms">The WHEN and THEN pairs, at least one, in order.</param>
/// <param name="Else">The value when no arm applies, or null for NULL.</param>
internal sealed record CaseExpression(int Line, SqlExpression? Operand, IReadOnlyList<CaseArm> Arms, SqlExpression? Else) : SqlExpression(Line)
{
    /// <inheritdoc/>
    public override IEnumerable<SqlExpression> GetChildren()
    {
        return new[] { Operand }.Concat(Arms.SelectMany(arm => new[] { arm.When, arm.Then })).Append(Else).OfType<SqlExpression>();
    }

    /// <inheritdoc/>
    public override T Accept<T>(IExpressionVisitor<T> visitor) => visitor.Visit(this);
}
