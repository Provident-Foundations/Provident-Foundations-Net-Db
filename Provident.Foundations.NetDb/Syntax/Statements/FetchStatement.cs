namespace Provident.Foundations.NetDb.Syntax.Statements;

/// <summary>
/// Represents a standalone <c>FETCH</c> statement that reads rows from the script's latest result.
/// </summary>
/// <remarks>
/// For example, <c>FETCH NEXT 10 ROWS</c> continues after the last fetched rows;
/// <c>FIRST</c> starts again at the first row. The statement is read-only and carries
/// the requested direction and row count to a statement visitor.
/// </remarks>
/// <param name="Line">The line on which FETCH is written.</param>
/// <param name="First">True for FIRST, false for NEXT.</param>
/// <param name="RowCount">The number of rows to fetch.</param>
internal sealed record FetchStatement(int Line, bool First, int RowCount) : SqlStatement(Line)
{
    /// <inheritdoc/>
    public override bool IsReadOnly => true;

    /// <inheritdoc/>
    public override T Accept<T>(IStatementVisitor<T> visitor) => visitor.Visit(this);
}
