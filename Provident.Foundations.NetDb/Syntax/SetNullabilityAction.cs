namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// ALTER [COLUMN] c { SET NOT NULL | DROP NOT NULL }.
/// </summary>
/// <param name="Line">The line on which the action starts.</param>
/// <param name="Column">The column's name.</param>
/// <param name="AllowNull">True for DROP NOT NULL.</param>
internal sealed record SetNullabilityAction(int Line, string Column, bool AllowNull) : AlterTableAction(Line)
{
    /// <inheritdoc/>
    public override void Accept(IAlterTableActionVisitor visitor) => visitor.Visit(this);
}
