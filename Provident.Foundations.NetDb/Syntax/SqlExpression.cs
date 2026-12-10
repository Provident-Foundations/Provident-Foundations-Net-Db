using Provident.Foundations.NetDb.Evaluation;

namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// A node of an expression's syntax tree.
/// </summary>
/// <remarks>
/// A tree records what was written and nothing more: names are not yet bound to columns, nor
/// parameters to values. <see cref="ExpressionParser"/> builds trees, and visitors such as
/// <see cref="ExpressionCompiler"/> give them meaning.
/// </remarks>
/// <param name="Line">The line on which the node starts, for errors found after parsing.</param>
internal abstract record SqlExpression(int Line)
{
    /// <summary>
    /// The node's operands, in the order written.
    /// </summary>
    public virtual IEnumerable<SqlExpression> Children => [];

    /// <summary>
    /// True when the node is, or holds, an aggregate such as COUNT(*).
    /// </summary>
    public bool HasAggregate => this is FunctionCall { IsAggregate: true } || Children.Any(child => child.HasAggregate);

    /// <summary>
    /// Hands the node to the visitor method for its kind.
    /// </summary>
    /// <typeparam name="T">
    /// What the visitor makes of a node.
    /// </typeparam>
    /// <param name="visitor">The visitor.</param>
    /// <returns>
    /// What the visitor made of this node.
    /// </returns>
    public abstract T Accept<T>(IExpressionVisitor<T> visitor);
}
