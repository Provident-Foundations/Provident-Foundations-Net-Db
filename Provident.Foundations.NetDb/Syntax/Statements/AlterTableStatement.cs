using Provident.Foundations.NetDb.Syntax.Actions;

namespace Provident.Foundations.NetDb.Syntax.Statements;

/// <summary>
/// Represents an <c>ALTER TABLE</c> statement and its ordered schema changes.
/// </summary>
/// <remarks>
/// This syntax-tree node records the target table and the actions a statement visitor
/// processes, for example <c>ALTER TABLE t ADD c INT</c>.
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
