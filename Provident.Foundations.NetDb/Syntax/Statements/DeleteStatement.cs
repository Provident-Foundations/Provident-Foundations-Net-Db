using Provident.Foundations.NetDb.Syntax.Expressions;

namespace Provident.Foundations.NetDb.Syntax.Statements;

/// <summary>
/// Represents a statement that removes rows from a table.
/// </summary>
/// <remarks>
/// A statement visitor processes the optional condition and output projection, as in
/// <c>DELETE FROM t WHERE id = 1</c>. The parser also represents <c>TRUNCATE</c> as
/// a delete without a condition; neither form resets the identity counter here.
/// <code>
/// DELETE [FROM] t [[AS] alias] [OUTPUT list] [WHERE condition] [RETURNING list]
/// TRUNCATE [TABLE] t
/// </code>
/// </remarks>
/// <param name="Line">The line on which DELETE or TRUNCATE is written.</param>
/// <param name="Table">The table's name.</param>
internal sealed record DeleteStatement(int Line, string Table) : SqlStatement(Line)
{
    /// <summary>
    /// The table's alias, or null.
    /// </summary>
    public string? Alias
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
