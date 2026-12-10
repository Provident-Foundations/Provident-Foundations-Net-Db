namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// MODIFY [COLUMN] column, which restates a column's whole definition.
/// </summary>
/// <param name="Line">The line on which the action starts.</param>
/// <param name="Column">The new definition.</param>
/// <param name="Keys">The keys the definition declares.</param>
internal sealed record ModifyColumnAction(int Line, ColumnDefinition Column, IReadOnlyList<KeyDefinition> Keys) : AlterTableAction(Line)
{
    /// <inheritdoc/>
    public override void Accept(IAlterTableActionVisitor visitor) => visitor.Visit(this);
}
