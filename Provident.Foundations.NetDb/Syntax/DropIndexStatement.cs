namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// DROP INDEX [CONCURRENTLY] [IF EXISTS] name [ON t] [CASCADE | RESTRICT].
/// </summary>
/// <param name="Line">The line on which DROP is written.</param>
/// <param name="Name">The index's name.</param>
/// <param name="Table">The table's name, or null to find the one index of that name.</param>
/// <param name="IfExists">True to do nothing when there is no such index.</param>
internal sealed record DropIndexStatement(int Line, string Name, string? Table, bool IfExists) : SqlStatement(Line)
{
    /// <inheritdoc/>
    public override T Accept<T>(IStatementVisitor<T> visitor) => visitor.Visit(this);
}
