using Provident.Foundations.NetDb.Syntax.Expressions;

namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// Represents a column name or wildcard in a SQL expression or projection.
/// </summary>
/// <remarks>
/// Examples include <c>price</c>, <c>t.price</c>, <c>*</c>, and <c>t.*</c>.
/// The parser records the name and optional qualifier; the referenced column is resolved
/// later when the expression or projection is processed. Wildcards are identified by
/// <see cref="IsStar"/> and are used in select, OUTPUT, or RETURNING lists.
/// </remarks>
/// <param name="Line">The line on which it is written.</param>
/// <param name="Qualifier">
/// The name before the column's, if any: the table, its alias, or INSERTED or DELETED in an OUTPUT
/// list. Any schema or database names before it are dropped.
/// </param>
/// <param name="Name">The column's name, unquoted; <c>*</c> for every column.</param>
internal sealed record ColumnReference(int Line, string? Qualifier, string Name) : SqlExpression(Line)
{
    /// <summary>
    /// True for <c>*</c> and <c>t.*</c>, which only a select, OUTPUT or RETURNING list holds.
    /// </summary>
    public bool IsStar => Name == SyntaxConstants.Tokens.Star;

    /// <inheritdoc/>
    public override T Accept<T>(IExpressionVisitor<T> visitor) => visitor.Visit(this);
}
