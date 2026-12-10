namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// COMMENT ON { TABLE t | COLUMN t.c } IS 'text' | NULL, which here only checks that its target
/// exists; the comment is dropped.
/// </summary>
/// <param name="Line">The line on which COMMENT is written.</param>
/// <param name="Table">The table's name.</param>
/// <param name="Column">The column's name, or null for a comment on the table.</param>
internal sealed record CommentStatement(int Line, string Table, string? Column) : SqlStatement(Line)
{
    /// <inheritdoc/>
    public override T Accept<T>(IStatementVisitor<T> visitor) => visitor.Visit(this);
}
