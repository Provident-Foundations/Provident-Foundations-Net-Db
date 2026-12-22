namespace Provident.Foundations.NetDb.Syntax.Actions;

/// <summary>
/// Represents one schema change within an <c>ALTER TABLE</c> statement.
/// </summary>
/// <remarks>
/// Derived records describe changes such as adding, dropping, or renaming a column or key.
/// The enclosing statement preserves their order, and <see cref="Accept"/> dispatches each
/// action to the appropriate visitor method.
/// </remarks>
/// <param name="Line">The line on which the action starts.</param>
internal abstract record AlterTableAction(int Line)
{
    /// <summary>
    /// Hands the action to the visitor method for its kind.
    /// </summary>
    /// <param name="visitor">The visitor.</param>
    public abstract void Accept(IAlterTableActionVisitor visitor);
}
