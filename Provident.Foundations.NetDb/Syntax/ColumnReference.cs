namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// A column named in an expression, or in a select list every column: <c>*</c> or <c>t.*</c>.
/// </summary>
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
    public bool IsStar => Name == "*";

    /// <inheritdoc/>
    public override T Accept<T>(IExpressionVisitor<T> visitor) => visitor.Visit(this);
}
