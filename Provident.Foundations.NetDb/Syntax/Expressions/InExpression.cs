namespace Provident.Foundations.NetDb.Syntax.Expressions;

/// <summary>
/// Represents a SQL <c>IN</c> predicate that compares a value with a list of expressions.
/// </summary>
/// <remarks>
/// For example, <c>status IN ('new', 'open')</c> tests membership in a value list.
/// <c>NOT IN</c> is represented by a surrounding <see cref="UnaryExpression"/>.
/// Visitors compile the predicate, and <see cref="GetChildren()"/> exposes the value
/// and list items for traversal; subqueries are not represented by this node.
/// </remarks>
/// <param name="Line">The line on which IN is written.</param>
/// <param name="Value">The value sought.</param>
/// <param name="Items">The list, at least one item.</param>
internal sealed record InExpression(int Line, SqlExpression Value, IReadOnlyList<SqlExpression> Items) : SqlExpression(Line)
{
    /// <inheritdoc/>
    public override IEnumerable<SqlExpression> GetChildren()
    {
        return Items.Prepend(Value);
    }

    /// <inheritdoc/>
    public override T Accept<T>(IExpressionVisitor<T> visitor) => visitor.Visit(this);
}
