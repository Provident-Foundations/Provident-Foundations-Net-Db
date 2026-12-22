namespace Provident.Foundations.NetDb.Syntax.Actions;

/// <summary>
/// Represents an <c>ALTER TABLE</c> action that changes a column's nullability.
/// </summary>
/// <remarks>
/// The parser records whether nulls are allowed, for example for
/// <c>ALTER COLUMN c SET NOT NULL</c>, so an alter-table visitor can apply the change.
/// </remarks>
/// <param name="Line">The line on which the action starts.</param>
/// <param name="Column">The column's name.</param>
/// <param name="AllowNull">True for DROP NOT NULL.</param>
internal sealed record SetNullabilityAction(int Line, string Column, bool AllowNull) : AlterTableAction(Line)
{
    /// <inheritdoc/>
    public override void Accept(IAlterTableActionVisitor visitor) => visitor.Visit(this);
}
