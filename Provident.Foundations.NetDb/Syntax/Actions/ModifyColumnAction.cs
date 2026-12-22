namespace Provident.Foundations.NetDb.Syntax.Actions;

/// <summary>
/// Represents an <c>ALTER TABLE MODIFY</c> action that restates a column definition.
/// </summary>
/// <remarks>
/// For example, <c>MODIFY COLUMN name VARCHAR(50)</c> supplies a replacement definition.
/// The action retains that definition and its declared keys for an alter-table visitor.
/// </remarks>
/// <param name="Line">The line on which the action starts.</param>
/// <param name="Column">The new definition.</param>
/// <param name="Keys">The keys the definition declares.</param>
internal sealed record ModifyColumnAction(int Line, ColumnDefinition Column, IReadOnlyList<KeyDefinition> Keys) : AlterTableAction(Line)
{
    /// <inheritdoc/>
    public override void Accept(IAlterTableActionVisitor visitor) => visitor.Visit(this);
}
