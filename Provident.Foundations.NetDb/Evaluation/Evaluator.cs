using System.Data;

namespace Provident.Foundations.NetDb.Evaluation;

/// <summary>
/// A compiled expression: computes its value for a group of rows.
/// </summary>
/// <remarks>
/// The group is one row while filtering or computing a row's values, every row of a group in an
/// aggregate query, and none (<see cref="ExpressionCompiler.NoRows"/>) when the statement reads no
/// table. Column references read the group's first row, NULL for an empty group.
/// </remarks>
/// <param name="group">The rows.</param>
/// <returns>
/// The value, or null for NULL.
/// </returns>
internal delegate object? Evaluator(DataRow[] group);
