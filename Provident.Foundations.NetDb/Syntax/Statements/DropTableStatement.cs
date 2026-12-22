namespace Provident.Foundations.NetDb.Syntax.Statements;

/// <summary>
/// Represents a <c>DROP TABLE</c> statement for one or more tables.
/// </summary>
/// <remarks>
/// The node carries the table names and existence and cascade options to a statement
/// visitor. For example, <c>DROP TABLE IF EXISTS t</c> tolerates a missing table.
/// </remarks>
/// <param name="Line">The line on which DROP is written.</param>
/// <param name="Names">The tables' names.</param>
/// <param name="IfExists">True to pass over tables that do not exist.</param>
/// <param name="Cascade">True to drop the foreign keys that refer to the tables.</param>
internal sealed record DropTableStatement(int Line, IReadOnlyList<string> Names, bool IfExists, bool Cascade) : SqlStatement(Line)
{
    /// <inheritdoc/>
    public override T Accept<T>(IStatementVisitor<T> visitor) => visitor.Visit(this);
}
