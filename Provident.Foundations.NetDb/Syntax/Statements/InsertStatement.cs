using Provident.Foundations.NetDb.Syntax.Expressions;

namespace Provident.Foundations.NetDb.Syntax.Statements;

/// <summary>
/// Represents an <c>INSERT</c> statement that adds rows to a table.
/// </summary>
/// <remarks>
/// The node describes the target, optional column and output lists, and either value
/// rows or a source query. A statement visitor uses these details to apply the insert;
/// for example, <c>INSERT INTO t (id) VALUES (1)</c> supplies one row.
/// <code>
/// INSERT [INTO] t [ ( c, ... ) ] [OUTPUT list]
///        { VALUES ( expr | DEFAULT, ... ) [, ( ... )]... | DEFAULT VALUES | [(] SELECT ... [)] } [RETURNING list]
/// </code>
/// DEFAULT VALUES is one row of no values.
/// </remarks>
/// <param name="Line">The line on which INSERT is written.</param>
/// <param name="Table">The table's name.</param>
internal sealed record InsertStatement(int Line, string Table) : SqlStatement(Line)
{
    /// <summary>
    /// The columns named, or null to fill every column, or every column but the identity.
    /// </summary>
    public IReadOnlyList<string>? Columns
    {
        get; init;
    }

    /// <summary>
    /// The rows of values, each value null for DEFAULT; empty when <see cref="Select"/> gives the rows.
    /// </summary>
    public IReadOnlyList<IReadOnlyList<SqlExpression?>> Rows { get; init; } = [];

    /// <summary>
    /// The query that gives the rows, or null.
    /// </summary>
    public SelectStatement? Select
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

    /// <inheritdoc/>
    public override T Accept<T>(IStatementVisitor<T> visitor) => visitor.Visit(this);
}
