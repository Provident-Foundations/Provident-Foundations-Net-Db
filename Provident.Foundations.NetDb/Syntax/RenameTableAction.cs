namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// RENAME TO new.
/// </summary>
/// <param name="Line">The line on which the action starts.</param>
/// <param name="NewName">The table's new name.</param>
internal sealed record RenameTableAction(int Line, string NewName) : AlterTableAction(Line)
{
    /// <inheritdoc/>
    public override void Accept(IAlterTableActionVisitor visitor) => visitor.Visit(this);
}
