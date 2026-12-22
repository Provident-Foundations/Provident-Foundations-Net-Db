using Provident.Foundations.NetDb.Syntax.Statements;

namespace Provident.Foundations.NetDb.Syntax.Expressions;

/// <summary>
/// Represents a SQL <c>EXISTS</c> predicate over a subquery.
/// </summary>
/// <remarks>
/// The predicate tests whether the query returns any rows and is never unknown. For example,
/// <c>EXISTS (SELECT id FROM t)</c> tests for a row in <c>t</c>. A visitor processes the
/// query; <c>NOT EXISTS</c> is represented by a surrounding <see cref="UnaryExpression"/>.
/// The subquery may name columns of the statement that holds it.
/// </remarks>
/// <param name="Line">The line on which EXISTS is written.</param>
/// <param name="Query">The subquery.</param>
internal sealed record ExistsExpression(int Line, SelectStatement Query) : SqlExpression(Line)
{
    /// <inheritdoc/>
    public override T Accept<T>(IExpressionVisitor<T> visitor) => visitor.Visit(this);
}
