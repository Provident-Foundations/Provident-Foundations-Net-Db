namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// ADD key.
/// </summary>
/// <param name="Line">The line on which the action starts.</param>
/// <param name="Key">The key.</param>
internal sealed record AddKeyAction(int Line, KeyDefinition Key) : AlterTableAction(Line)
{
    /// <inheritdoc/>
    public override void Accept(IAlterTableActionVisitor visitor) => visitor.Visit(this);
}
