using Provident.Foundations.NetDb.Syntax.Expressions;

namespace Provident.Foundations.NetDb.Syntax.Statements;

/// <summary>
/// Represents an <c>UPDATE</c> statement that changes rows in a table.
/// </summary>
/// <remarks>
/// The parser records ordered assignments, an optional row condition, and an optional
/// output projection for a statement visitor to process. For example,
/// <c>UPDATE t SET price = 1 WHERE id = 2</c> targets matching rows.
/// <code>
/// UPDATE t [[AS] alias] SET c = expr | DEFAULT [, ...]... [OUTPUT list] [WHERE condition] [RETURNING list]
/// </code>
/// </remarks>
/// <param name="Line">The line on which UPDATE is written.</param>
/// <param name="Table">The table's name.</param>
internal sealed record UpdateStatement(int Line, string Table) : SqlStatement(Line)
{
    /// <summary>
    /// The table's alias, or null.
    /// </summary>
    public string? Alias
    {
        get; init;
    }

    /// <summary>
    /// The assignments, in order.
    /// </summary>
    public required IReadOnlyList<Assignment> Sets
    {
        get; init;
    }

    /// <summary>
    /// The OUTPUT or RETURNING list, or null.
    /// </summary>
    public IReadOnlyList<SelectItem>? Output
    {
        get; init;
    }

    /// <summary>
    /// The condition rows must meet, or null for every row.
    /// </summary>
    public SqlExpression? Where
    {
        get; init;
    }

    /// <inheritdoc/>
    public override T Accept<T>(IStatementVisitor<T> visitor) => visitor.Visit(this);
}
