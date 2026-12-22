using Provident.Foundations.NetDb.Syntax.Expressions;

namespace Provident.Foundations.NetDb.Syntax.Statements;

/// <summary>
/// Represents a <c>SELECT</c> query and its clauses as a syntax tree.
/// </summary>
/// <remarks>
/// The parser records the projection, sources, filters, grouping, ordering, and row limits
/// for a statement visitor to process. This node also represents subqueries, for example
/// <c>SELECT id FROM t WHERE active = TRUE</c>.
/// <code>
/// SELECT [DISTINCT | ALL] [TOP term] item [, item]...
///   [FROM source [[AS] alias] [WITH ( hints )]
///     [{ [INNER] JOIN | LEFT [OUTER] JOIN } source [[AS] alias] ON condition]...]
///   [WHERE condition] [GROUP BY expr [, expr]...] [HAVING condition]
///   [ORDER BY expr [ASC | DESC] [NULLS FIRST | NULLS LAST] [, ...]...]
///   [LIMIT term [OFFSET term] | [OFFSET term { ROW | ROWS }] [FETCH { FIRST | NEXT } [term] { ROW | ROWS } ONLY]]
/// source := t | ( SELECT ... )
/// item := * | t.* | expr [[AS] alias]
/// </code>
/// TOP, LIMIT and FETCH all become <see cref="Limit"/>.
/// </remarks>
/// <param name="Line">The line on which SELECT is written.</param>
internal sealed record SelectStatement(int Line) : SqlStatement(Line)
{
    /// <summary>
    /// True to drop repeated rows.
    /// </summary>
    public bool Distinct
    {
        get; init;
    }

    /// <summary>
    /// The items.
    /// </summary>
    public required IReadOnlyList<SelectItem> Items
    {
        get; init;
    }

    /// <summary>
    /// The name of the table read, or null when the statement reads none or reads <see cref="Subquery"/>.
    /// </summary>
    public string? Table
    {
        get; init;
    }

    /// <summary>
    /// The SELECT whose rows are read in place of a table, as in <c>FROM (SELECT ...) alias</c>, or null.
    /// </summary>
    public SelectStatement? Subquery
    {
        get; init;
    }

    /// <summary>
    /// The alias of the table or subquery, or null.
    /// </summary>
    public string? Alias
    {
        get; init;
    }

    /// <summary>
    /// The tables or subqueries joined to the first, in order; empty when the statement joins none.
    /// </summary>
    public IReadOnlyList<JoinClause> Joins { get; init; } = [];

    /// <summary>
    /// The condition rows must meet, or null.
    /// </summary>
    public SqlExpression? Where
    {
        get; init;
    }

    /// <summary>
    /// The values that group the rows; empty when the statement does not group.
    /// </summary>
    public IReadOnlyList<SqlExpression> GroupBy { get; init; } = [];

    /// <summary>
    /// The condition groups must meet, or null.
    /// </summary>
    public SqlExpression? Having
    {
        get; init;
    }

    /// <summary>
    /// The sort keys, most significant first.
    /// </summary>
    public IReadOnlyList<OrderItem> OrderBy { get; init; } = [];

    /// <summary>
    /// The most rows to return, from TOP, LIMIT or FETCH, or null for no limit.
    /// </summary>
    public SqlExpression? Limit
    {
        get; init;
    }

    /// <summary>
    /// The number of rows to skip, or null.
    /// </summary>
    public SqlExpression? Offset
    {
        get; init;
    }

    /// <summary>
    /// True when the statement groups its rows: it has GROUP BY, or an aggregate in its select list,
    /// HAVING or ORDER BY, so that the whole table is one group.
    /// </summary>
    public bool IsGrouped => GroupBy.Count > 0 || Items.Any(item => item.Value.HasAggregate)
        || Having?.HasAggregate == true || OrderBy.Any(key => key.Value.HasAggregate);

    /// <inheritdoc/>
    public override bool IsReadOnly => true;

    /// <inheritdoc/>
    public override T Accept<T>(IStatementVisitor<T> visitor) => visitor.Visit(this);
}
