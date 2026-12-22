namespace Provident.Foundations.NetDb.Syntax.Actions;

/// <summary>
/// Represents an <c>ALTER TABLE DROP</c> action for a column or constraint.
/// </summary>
/// <remarks>
/// The node retains the target name, its kind, and the optional existence check for
/// an alter-table visitor. For example, <c>DROP COLUMN old_name</c> targets a column.
/// </remarks>
/// <param name="Line">The line on which the action starts.</param>
/// <param name="Name">The column's or constraint's name.</param>
/// <param name="Target">What the name names.</param>
/// <param name="IfExists">True to do nothing when there is no such thing.</param>
internal sealed record DropAction(int Line, string Name, DropTarget Target, bool IfExists) : AlterTableAction(Line)
{
    /// <inheritdoc/>
    public override void Accept(IAlterTableActionVisitor visitor) => visitor.Visit(this);
}
