namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// A SQL type, mapped to the CLR type that holds its values.
/// </summary>
/// <param name="ClrType">The CLR type.</param>
/// <param name="MaxLength">For text, the longest value allowed; -1 for no limit, and for other types.</param>
internal sealed record ColumnType(Type ClrType, int MaxLength);
