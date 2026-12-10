namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// What ALTER TABLE ... DROP names.
/// </summary>
internal enum DropTarget
{
    /// <summary>
    /// A bare name: the column of that name if there is one, otherwise the constraint.
    /// </summary>
    Either,

    /// <summary>
    /// DROP COLUMN.
    /// </summary>
    Column,

    /// <summary>
    /// DROP CONSTRAINT.
    /// </summary>
    Constraint,
}
