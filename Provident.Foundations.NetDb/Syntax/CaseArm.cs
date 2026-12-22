using Provident.Foundations.NetDb.Syntax.Expressions;

namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// Represents one <c>WHEN ... THEN ...</c> branch of a SQL <c>CASE</c> expression.
/// </summary>
/// <remarks>
/// In a simple <c>CASE</c>, the <c>WHEN</c> expression is compared with the case operand;
/// in a searched <c>CASE</c>, it is a condition. The associated <c>THEN</c> expression
/// supplies the result when the branch matches.
/// </remarks>
/// <param name="When">The condition, or the value compared with the CASE's operand.</param>
/// <param name="Then">The value when the arm applies.</param>
internal sealed record CaseArm(SqlExpression When, SqlExpression Then);
