namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// ADD [COLUMN] column.
/// </summary>
/// <param name="Line">The line on which the action starts.</param>
/// <param name="Column">The column.</param>
/// <param name="Keys">The keys the column declares.</param>
internal sealed record AddColumnAction(int Line, ColumnDefinition Column, IReadOnlyList<KeyDefinition> Keys) : AlterTableAction(Line)
{
    /// <inheritdoc/>
    public override void Accept(IAlterTableActionVisitor visitor) => visitor.Visit(this);
}
