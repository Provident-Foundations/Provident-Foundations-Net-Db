namespace Provident.Foundations.NetDb.Syntax.Statements;

/// <summary>
/// Represents the base node of a parsed SQL statement.
/// </summary>
/// <remarks>
/// Derived records hold the clauses and definitions for statements such as <c>SELECT</c>
/// and <c>CREATE TABLE</c>. Each node dispatches to a statement visitor and identifies
/// whether it is read-only for execution. A tree records what was written; names are not looked up until the statement runs.
/// <see cref="ScriptParser"/> builds trees, and visitors carry them out.
/// </remarks>
/// <param name="Line">The line on which the statement starts, for its errors.</param>
internal abstract record SqlStatement(int Line)
{
    /// <summary>
    /// True when the statement only reads, so a script of such statements may run under the read lock.
    /// </summary>
    public virtual bool IsReadOnly => false;

    /// <summary>
    /// Hands the statement to the visitor method for its kind.
    /// </summary>
    /// <typeparam name="T">
    /// What the visitor makes of a statement.
    /// </typeparam>
    /// <param name="visitor">The visitor.</param>
    /// <returns>
    /// What the visitor made of this statement.
    /// </returns>
    public abstract T Accept<T>(IStatementVisitor<T> visitor);
}
