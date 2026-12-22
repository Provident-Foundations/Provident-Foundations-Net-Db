namespace Provident.Foundations.NetDb.Syntax.Actions;

/// <summary>
/// Represents an <c>ALTER TABLE ADD [COLUMN]</c> action that introduces a column.
/// </summary>
/// <remarks>
/// The parser captures the column definition and any keys declared with it, for example
/// <c>ADD id INT PRIMARY KEY</c>. A visitor processes the action as part of the enclosing
/// table alteration.
/// </remarks>
/// <param name="Line">The line on which the action starts.</param>
/// <param name="Column">The column.</param>
/// <param name="Keys">The keys the column declares.</param>
internal sealed record AddColumnAction(int Line, ColumnDefinition Column, IReadOnlyList<KeyDefinition> Keys) : AlterTableAction(Line)
{
    /// <inheritdoc/>
    public override void Accept(IAlterTableActionVisitor visitor) => visitor.Visit(this);
}
