using Provident.Foundations.NetDb.Syntax.Actions;

namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// Represents an <c>ALTER TABLE</c> action that renames the target table.
/// </summary>
/// <remarks>
/// The action carries the new name, as in <c>RENAME TO new_name</c>, to the
/// alter-table visitor. Subsequent actions in the statement use the renamed table.
/// </remarks>
/// <param name="Line">The line on which the action starts.</param>
/// <param name="NewName">The table's new name.</param>
internal sealed record RenameTableAction(int Line, string NewName) : AlterTableAction(Line)
{
    /// <inheritdoc/>
    public override void Accept(IAlterTableActionVisitor visitor) => visitor.Visit(this);
}
