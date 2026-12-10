namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// One WHEN ... THEN ... of a CASE.
/// </summary>
/// <param name="When">The condition, or the value compared with the CASE's operand.</param>
/// <param name="Then">The value when the arm applies.</param>
internal sealed record CaseArm(SqlExpression When, SqlExpression Then);
