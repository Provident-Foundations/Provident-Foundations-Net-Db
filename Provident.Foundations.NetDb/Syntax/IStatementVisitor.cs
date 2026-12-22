using Provident.Foundations.NetDb.Syntax.Statements;

namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// Makes something of each kind of statement: one method per kind, so that a new kind of statement
/// cannot be added without every visitor learning it.
/// </summary>
/// <typeparam name="T">
/// What the visitor makes of a statement.
/// </typeparam>
internal interface IStatementVisitor<out T>
{
    /// <summary>
    /// Visits a SELECT.
    /// </summary>
    /// <param name="node">The node.</param>
    /// <returns>
    /// What the visitor makes of it.
    /// </returns>
    T Visit(SelectStatement node);

    /// <summary>
    /// Visits an INSERT.
    /// </summary>
    /// <param name="node">The node.</param>
    /// <returns>
    /// What the visitor makes of it.
    /// </returns>
    T Visit(InsertStatement node);

    /// <summary>
    /// Visits an UPDATE.
    /// </summary>
    /// <param name="node">The node.</param>
    /// <returns>
    /// What the visitor makes of it.
    /// </returns>
    T Visit(UpdateStatement node);

    /// <summary>
    /// Visits a DELETE or TRUNCATE.
    /// </summary>
    /// <param name="node">The node.</param>
    /// <returns>
    /// What the visitor makes of it.
    /// </returns>
    T Visit(DeleteStatement node);

    /// <summary>
    /// Visits a CREATE TABLE.
    /// </summary>
    /// <param name="node">The node.</param>
    /// <returns>
    /// What the visitor makes of it.
    /// </returns>
    T Visit(CreateTableStatement node);

    /// <summary>
    /// Visits a DROP TABLE.
    /// </summary>
    /// <param name="node">The node.</param>
    /// <returns>
    /// What the visitor makes of it.
    /// </returns>
    T Visit(DropTableStatement node);

    /// <summary>
    /// Visits an ALTER TABLE.
    /// </summary>
    /// <param name="node">The node.</param>
    /// <returns>
    /// What the visitor makes of it.
    /// </returns>
    T Visit(AlterTableStatement node);

    /// <summary>
    /// Visits a CREATE INDEX.
    /// </summary>
    /// <param name="node">The node.</param>
    /// <returns>
    /// What the visitor makes of it.
    /// </returns>
    T Visit(CreateIndexStatement node);

    /// <summary>
    /// Visits a DROP INDEX.
    /// </summary>
    /// <param name="node">The node.</param>
    /// <returns>
    /// What the visitor makes of it.
    /// </returns>
    T Visit(DropIndexStatement node);

    /// <summary>
    /// Visits a COMMENT ON.
    /// </summary>
    /// <param name="node">The node.</param>
    /// <returns>
    /// What the visitor makes of it.
    /// </returns>
    T Visit(CommentStatement node);

    /// <summary>
    /// Visits a FETCH statement.
    /// </summary>
    /// <param name="node">The node.</param>
    /// <returns>
    /// What the visitor makes of it.
    /// </returns>
    T Visit(FetchStatement node);
}
