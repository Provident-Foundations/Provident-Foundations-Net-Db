using Provident.Foundations.NetDb.Syntax.Expressions;

namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// Makes something of each kind of expression node: one method per kind, so that a new kind of
/// node cannot be added without every visitor learning it.
/// </summary>
/// <typeparam name="T">
/// What the visitor makes of a node.
/// </typeparam>
internal interface IExpressionVisitor<out T>
{
    /// <summary>
    /// Visits a literal.
    /// </summary>
    /// <param name="node">The node.</param>
    /// <returns>
    /// What the visitor makes of it.
    /// </returns>
    T Visit(Literal node);

    /// <summary>
    /// Visits a parameter.
    /// </summary>
    /// <param name="node">The node.</param>
    /// <returns>
    /// What the visitor makes of it.
    /// </returns>
    T Visit(Parameter node);

    /// <summary>
    /// Visits a column reference.
    /// </summary>
    /// <param name="node">The node.</param>
    /// <returns>
    /// What the visitor makes of it.
    /// </returns>
    T Visit(ColumnReference node);

    /// <summary>
    /// Visits NOT or a minus sign.
    /// </summary>
    /// <param name="node">The node.</param>
    /// <returns>
    /// What the visitor makes of it.
    /// </returns>
    T Visit(UnaryExpression node);

    /// <summary>
    /// Visits a logical, comparison or arithmetic operator.
    /// </summary>
    /// <param name="node">The node.</param>
    /// <returns>
    /// What the visitor makes of it.
    /// </returns>
    T Visit(BinaryExpression node);

    /// <summary>
    /// Visits IS [NOT] NULL.
    /// </summary>
    /// <param name="node">The node.</param>
    /// <returns>
    /// What the visitor makes of it.
    /// </returns>
    T Visit(IsNullExpression node);

    /// <summary>
    /// Visits BETWEEN.
    /// </summary>
    /// <param name="node">The node.</param>
    /// <returns>
    /// What the visitor makes of it.
    /// </returns>
    T Visit(BetweenExpression node);

    /// <summary>
    /// Visits IN ( list ).
    /// </summary>
    /// <param name="node">The node.</param>
    /// <returns>
    /// What the visitor makes of it.
    /// </returns>
    T Visit(InExpression node);

    /// <summary>
    /// Visits EXISTS ( subquery ).
    /// </summary>
    /// <param name="node">The node.</param>
    /// <returns>
    /// What the visitor makes of it.
    /// </returns>
    T Visit(ExistsExpression node);

    /// <summary>
    /// Visits LIKE or ILIKE.
    /// </summary>
    /// <param name="node">The node.</param>
    /// <returns>
    /// What the visitor makes of it.
    /// </returns>
    T Visit(LikeExpression node);

    /// <summary>
    /// Visits a function call or aggregate.
    /// </summary>
    /// <param name="node">The node.</param>
    /// <returns>
    /// What the visitor makes of it.
    /// </returns>
    T Visit(FunctionCall node);

    /// <summary>
    /// Visits CASE.
    /// </summary>
    /// <param name="node">The node.</param>
    /// <returns>
    /// What the visitor makes of it.
    /// </returns>
    T Visit(CaseExpression node);

    /// <summary>
    /// Visits a conversion.
    /// </summary>
    /// <param name="node">The node.</param>
    /// <returns>
    /// What the visitor makes of it.
    /// </returns>
    T Visit(CastExpression node);
}
