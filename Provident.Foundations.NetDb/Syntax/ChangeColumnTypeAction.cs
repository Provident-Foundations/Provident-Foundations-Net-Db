namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// ALTER [COLUMN] c [SET DATA] TYPE type, or SQL Server's ALTER COLUMN c type [NULL | NOT NULL].
/// </summary>
/// <param name="Line">The line on which the action starts.</param>
/// <param name="Column">The column's name.</param>
/// <param name="Type">The new type.</param>
/// <param name="AllowNull">For the SQL Server form, whether the column accepts NULL afterwards (true unless NOT NULL follows); null to leave that alone.</param>
internal sealed record ChangeColumnTypeAction(int Line, string Column, ColumnType Type, bool? AllowNull) : AlterTableAction(Line)
{
    /// <inheritdoc/>
    public override void Accept(IAlterTableActionVisitor visitor) => visitor.Visit(this);
}
