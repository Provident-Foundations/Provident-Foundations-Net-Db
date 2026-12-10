namespace Provident.Foundations.NetDb.Evaluation;

/// <summary>
/// A compiled item of a select, OUTPUT or RETURNING list: one column of the result.
/// </summary>
/// <param name="Name">The column's name: its alias, else the name of the column it merely names, else null.</param>
/// <param name="Value">Computes the column's value.</param>
/// <param name="Type">The column's type when the item merely names a table column; null to take it from the values.</param>
internal sealed record CompiledColumn(string? Name, Evaluator Value, Type? Type);
