namespace Provident.Foundations.NetDb.Syntax.Actions;

/// <summary>
/// Represents an <c>ALTER TABLE</c> action that sets or removes a column default.
/// </summary>
/// <remarks>
/// The node carries the column name and the written default to an alter-table visitor,
/// for example <c>ALTER COLUMN c SET DEFAULT 1</c>. <c>DROP DEFAULT</c> is represented
/// as setting the default to <c>NULL</c>.
/// </remarks>
/// <param name="Line">The line on which the action starts.</param>
/// <param name="Column">The column's name.</param>
/// <param name="Default">The default as written; <c>NULL</c> to remove it.</param>
internal sealed record SetDefaultAction(int Line, string Column, string Default) : AlterTableAction(Line)
{
    /// <inheritdoc/>
    public override void Accept(IAlterTableActionVisitor visitor) => visitor.Visit(this);
}
