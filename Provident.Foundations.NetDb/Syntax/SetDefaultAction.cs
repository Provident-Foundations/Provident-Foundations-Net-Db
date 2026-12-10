namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// ALTER [COLUMN] c { SET DEFAULT literal | DROP DEFAULT }; DROP DEFAULT is SET DEFAULT NULL.
/// </summary>
/// <param name="Line">The line on which the action starts.</param>
/// <param name="Column">The column's name.</param>
/// <param name="Default">The default as written; <c>NULL</c> to remove it.</param>
internal sealed record SetDefaultAction(int Line, string Column, string Default) : AlterTableAction(Line)
{
    /// <inheritdoc/>
    public override void Accept(IAlterTableActionVisitor visitor) => visitor.Visit(this);
}
