namespace Provident.Foundations.NetDb.Syntax.Statements;

/// <summary>
/// Represents a <c>DROP INDEX</c> statement.
/// </summary>
/// <remarks>
/// The node identifies the index and optionally its table, as in <c>DROP INDEX ix ON t</c>.
/// A statement visitor uses the existence flag to determine how to handle a missing index.
/// </remarks>
/// <param name="Line">The line on which DROP is written.</param>
/// <param name="Name">The index's name.</param>
/// <param name="Table">The table's name, or null to find the one index of that name.</param>
/// <param name="IfExists">True to do nothing when there is no such index.</param>
internal sealed record DropIndexStatement(int Line, string Name, string? Table, bool IfExists) : SqlStatement(Line)
{
    /// <inheritdoc/>
    public override T Accept<T>(IStatementVisitor<T> visitor) => visitor.Visit(this);
}
