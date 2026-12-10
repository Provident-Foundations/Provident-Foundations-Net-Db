namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// DROP [CONSTRAINT | COLUMN] [IF EXISTS] name [RESTRICT].
/// </summary>
/// <param name="Line">The line on which the action starts.</param>
/// <param name="Name">The column's or constraint's name.</param>
/// <param name="Target">What the name names.</param>
/// <param name="IfExists">True to do nothing when there is no such thing.</param>
internal sealed record DropAction(int Line, string Name, DropTarget Target, bool IfExists) : AlterTableAction(Line)
{
    /// <inheritdoc/>
    public override void Accept(IAlterTableActionVisitor visitor) => visitor.Visit(this);
}
