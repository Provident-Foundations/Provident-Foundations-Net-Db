using Provident.Foundations.NetDb.Syntax.Actions;

namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// Carries out each kind of ALTER TABLE action: one method per kind.
/// </summary>
internal interface IAlterTableActionVisitor
{
    /// <summary>
    /// Carries out ADD COLUMN.
    /// </summary>
    /// <param name="action">The action.</param>
    void Visit(AddColumnAction action);

    /// <summary>
    /// Carries out ADD of a key.
    /// </summary>
    /// <param name="action">The action.</param>
    void Visit(AddKeyAction action);

    /// <summary>
    /// Carries out DROP.
    /// </summary>
    /// <param name="action">The action.</param>
    void Visit(DropAction action);

    /// <summary>
    /// Carries out a change of a column's type.
    /// </summary>
    /// <param name="action">The action.</param>
    void Visit(ChangeColumnTypeAction action);

    /// <summary>
    /// Carries out SET NOT NULL or DROP NOT NULL.
    /// </summary>
    /// <param name="action">The action.</param>
    void Visit(SetNullabilityAction action);

    /// <summary>
    /// Carries out SET DEFAULT or DROP DEFAULT.
    /// </summary>
    /// <param name="action">The action.</param>
    void Visit(SetDefaultAction action);

    /// <summary>
    /// Carries out MODIFY.
    /// </summary>
    /// <param name="action">The action.</param>
    void Visit(ModifyColumnAction action);

    /// <summary>
    /// Carries out RENAME TO.
    /// </summary>
    /// <param name="action">The action.</param>
    void Visit(RenameTableAction action);

    /// <summary>
    /// Carries out RENAME COLUMN.
    /// </summary>
    /// <param name="action">The action.</param>
    void Visit(RenameColumnAction action);
}
