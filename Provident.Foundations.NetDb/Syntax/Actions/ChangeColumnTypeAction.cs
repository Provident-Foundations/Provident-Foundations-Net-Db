namespace Provident.Foundations.NetDb.Syntax.Actions;

/// <summary>
/// Represents an <c>ALTER TABLE</c> action that changes a column's type.
/// </summary>
/// <remarks>
/// The parser supports forms such as <c>ALTER COLUMN c TYPE INT</c> and SQL Server's
/// <c>ALTER COLUMN c INT NOT NULL</c>. The optional nullability setting is retained
/// alongside the new type for the alter-table visitor.
/// </remarks>
/// <param name="Line">The line on which the action starts.</param>
/// <param name="Column">The column's name.</param>
/// <param name="Type">The new type.</param>
/// <param name="AllowNull">For the SQL Server form, whether the column accepts NULL afterwards (true unless NOT NULL follows); null to leave that alone.</param>
internal sealed record ChangeColumnTypeAction(int Line, string Column, ColumnType Type, bool? AllowNull) : AlterTableAction(Line)
{
    /// <inheritdoc/>
    public override void Accept(IAlterTableActionVisitor visitor) => visitor.Visit(this);
}
