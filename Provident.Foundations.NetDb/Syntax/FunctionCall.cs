using Provident.Foundations.NetDb.Syntax.Expressions;

namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// A call of a function or an aggregate, or a parameterless built-in value such as CURRENT_TIMESTAMP
/// or @@IDENTITY.
/// </summary>
/// <remarks>
/// The parser creates this node for calls such as <c>COUNT(*)</c> and <c>SUM(price)</c>.
/// Visitors use the name and argument expressions to compile the call, while
/// <see cref="GetChildren()"/> exposes those arguments for traversal. Whether the function
/// exists and takes that many arguments is settled when the call is compiled.
/// </remarks>
/// <param name="Line">The line on which the name is written.</param>
/// <param name="Name">The function's name, in upper case.</param>
/// <param name="Arguments">The arguments; none for <c>COUNT(*)</c>.</param>
/// <param name="Distinct">True for an aggregate of DISTINCT values.</param>
internal sealed record FunctionCall(int Line, string Name, IReadOnlyList<SqlExpression> Arguments, bool Distinct) : SqlExpression(Line)
{
    /// <summary>
    /// True for COUNT, SUM, AVG, MIN and MAX, which read every row of a group.
    /// </summary>
    public bool IsAggregate => IsAggregateName(Name);

    /// <inheritdoc/>
    public override IEnumerable<SqlExpression> GetChildren()
    {
        return Arguments;
    }

    /// <summary>
    /// Tells whether a function name is an aggregate's.
    /// </summary>
    /// <param name="name">The name, in upper case.</param>
    /// <returns>
    /// True for COUNT, SUM, AVG, MIN and MAX.
    /// </returns>
    public static bool IsAggregateName(string name) => name is SyntaxConstants.Keywords.Count or SyntaxConstants.Keywords.Sum or SyntaxConstants.Keywords.Avg or SyntaxConstants.Keywords.Min or SyntaxConstants.Keywords.Max;

    /// <inheritdoc/>
    public override T Accept<T>(IExpressionVisitor<T> visitor) => visitor.Visit(this);
}
