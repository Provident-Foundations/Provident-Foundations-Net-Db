namespace Provident.Foundations.NetDb.Syntax.Statements;

/// <summary>
/// Represents a <c>CREATE TABLE</c> statement and its schema definitions.
/// </summary>
/// <remarks>
/// The parser collects the table's columns and keys for a statement visitor to apply,
/// for example <c>CREATE TABLE t (id INT PRIMARY KEY)</c>.
/// <code>
/// CREATE TABLE [IF NOT EXISTS] t ( { column | key } [, ...]... ) [options]
/// </code>
/// See <see cref="ColumnDefinition"/> and <see cref="KeyDefinition"/>.
/// </remarks>
/// <param name="Line">The line on which CREATE is written.</param>
/// <param name="Name">The table's name.</param>
/// <param name="IfNotExists">True to do nothing when the table exists.</param>
/// <param name="Columns">The columns, in order.</param>
/// <param name="Keys">The keys, declared with the table or its columns, in the order written.</param>
internal sealed record CreateTableStatement(int Line, string Name, bool IfNotExists, IReadOnlyList<ColumnDefinition> Columns,
    IReadOnlyList<KeyDefinition> Keys) : SqlStatement(Line)
{
    /// <inheritdoc/>
    public override T Accept<T>(IStatementVisitor<T> visitor) => visitor.Visit(this);
}
