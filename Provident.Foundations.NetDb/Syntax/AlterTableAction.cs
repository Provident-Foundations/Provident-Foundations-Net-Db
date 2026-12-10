namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// One action of an ALTER TABLE.
/// </summary>
/// <param name="Line">The line on which the action starts.</param>
internal abstract record AlterTableAction(int Line)
{
    /// <summary>
    /// Hands the action to the visitor method for its kind.
    /// </summary>
    /// <param name="visitor">The visitor.</param>
    public abstract void Accept(IAlterTableActionVisitor visitor);
}
