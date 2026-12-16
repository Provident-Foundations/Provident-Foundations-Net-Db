namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// COMMENT ON { TABLE t | COLUMN t.c } IS 'text' | NULL, which stores the description of a table
/// or column; NULL removes it.
/// </summary>
/// <param name="Line">The line on which COMMENT is written.</param>
/// <param name="Table">The table's name.</param>
/// <param name="Column">The column's name, or null for a comment on the table.</param>
/// <param name="Text">The description, or null to remove it.</param>
internal sealed record CommentStatement(int Line, string Table, string? Column, string? Text) : SqlStatement(Line)
{
    /// <inheritdoc/>
    public override T Accept<T>(IStatementVisitor<T> visitor) => visitor.Visit(this);
}
