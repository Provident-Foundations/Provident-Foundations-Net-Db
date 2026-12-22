namespace Provident.Foundations.NetDb.Syntax.Actions;

/// <summary>
/// Represents an <c>ALTER TABLE ADD</c> action that adds a table key.
/// </summary>
/// <remarks>
/// The action carries a primary, unique, or foreign key definition, such as
/// <c>ADD UNIQUE (email)</c>, to the alter-table visitor for processing.
/// </remarks>
/// <param name="Line">The line on which the action starts.</param>
/// <param name="Key">The key.</param>
internal sealed record AddKeyAction(int Line, KeyDefinition Key) : AlterTableAction(Line)
{
    /// <inheritdoc/>
    public override void Accept(IAlterTableActionVisitor visitor) => visitor.Visit(this);
}
