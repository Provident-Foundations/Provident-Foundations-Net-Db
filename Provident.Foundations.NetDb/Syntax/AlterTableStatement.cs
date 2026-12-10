namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// ALTER TABLE [ONLY] t action [, action]...
/// </summary>
/// <remarks>
/// An action without a verb repeats the previous ADD or DROP, as in <c>ADD a INT, b INT</c> and
/// <c>DROP COLUMN a, b</c>. ADD of a CHECK leaves no action.
/// </remarks>
/// <param name="Line">The line on which ALTER is written.</param>
/// <param name="Table">The table's name; a RENAME TO renames it for the actions after it.</param>
/// <param name="Actions">The actions, in order.</param>
internal sealed record AlterTableStatement(int Line, string Table, IReadOnlyList<AlterTableAction> Actions) : SqlStatement(Line)
{
    /// <inheritdoc/>
    public override T Accept<T>(IStatementVisitor<T> visitor) => visitor.Visit(this);
}
