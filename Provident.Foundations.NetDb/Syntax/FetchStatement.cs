namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// FETCH { FIRST | NEXT } n { ROW | ROWS } [ONLY], which returns rows from the most recent result
/// of the script: FIRST starts again at its first row, NEXT carries on after the rows last fetched.
/// </summary>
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
