namespace Provident.Foundations.NetDb.Syntax.Statements;

/// <summary>
/// Represents a <c>COMMENT ON</c> statement for a table or column.
/// </summary>
/// <remarks>
/// The statement records a description, for example <c>COMMENT ON TABLE t IS 'Orders'</c>.
/// SQL <c>NULL</c> removes the description. A statement visitor uses the stored target
/// and text to apply the metadata change.
/// </remarks>
/// <param name="Line">The line on which COMMENT is written.</param>
/// <param name="Table">The table's name.</param>
/// <param name="Column">The column's name, or null for a comment on the table.</param>
/// <param name="Text">The description, or null to remove it.</param>
internal sealed record CommentStatement(int Line, string Table, string? Column, string? Text) : SqlStatement(Line)
{
    /// <inheritdoc/>
    public override T Accept<T>(IStatementVisitor<T> visitor) => visitor.Visit(this);
}
