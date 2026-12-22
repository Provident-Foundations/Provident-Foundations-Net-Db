using Provident.Foundations.NetDb.Syntax.Actions;

namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// Represents an <c>ALTER TABLE</c> action that renames a column.
/// </summary>
/// <remarks>
/// The parser records the old and new names, as in <c>RENAME COLUMN old_name TO new_name</c>,
/// for the alter-table visitor to apply.
/// </remarks>
/// <param name="Line">The line on which the action starts.</param>
/// <param name="Column">The column's name.</param>
/// <param name="NewName">Its new name.</param>
internal sealed record RenameColumnAction(int Line, string Column, string NewName) : AlterTableAction(Line)
{
    /// <inheritdoc/>
    public override void Accept(IAlterTableActionVisitor visitor) => visitor.Visit(this);
}
