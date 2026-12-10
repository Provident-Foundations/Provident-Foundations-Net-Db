namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// RENAME [COLUMN] c TO new.
/// </summary>
/// <param name="Line">The line on which the action starts.</param>
/// <param name="Column">The column's name.</param>
/// <param name="NewName">Its new name.</param>
internal sealed record RenameColumnAction(int Line, string Column, string NewName) : AlterTableAction(Line)
{
    /// <inheritdoc/>
    public override void Accept(IAlterTableActionVisitor visitor) => visitor.Visit(this);
}
