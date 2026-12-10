namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// CREATE INDEX.
/// </summary>
/// <remarks>
/// <code>
/// CREATE [UNIQUE] [CLUSTERED | NONCLUSTERED] INDEX [CONCURRENTLY] [IF NOT EXISTS] [name] ON [ONLY] t
///     [USING method] ( c [ASC | DESC], ... ) [INCLUDE ( c, ... )] [options]
/// </code>
/// The method, sort orders, INCLUDE list and storage options are read and dropped.
/// </remarks>
/// <param name="Line">The line on which CREATE is written.</param>
/// <param name="Name">The index's name, or null to have one made up.</param>
/// <param name="Table">The table's name.</param>
/// <param name="Unique">True for a unique index.</param>
/// <param name="Columns">The indexed columns.</param>
/// <param name="IfNotExists">True to do nothing when the table has an index of that name.</param>
internal sealed record CreateIndexStatement(int Line, string? Name, string Table, bool Unique, IReadOnlyList<string> Columns,
    bool IfNotExists) : SqlStatement(Line)
{
    /// <inheritdoc/>
    public override T Accept<T>(IStatementVisitor<T> visitor) => visitor.Visit(this);
}
