namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// Represents a SQL type mapped to the CLR type used to hold its values.
/// </summary>
/// <remarks>
/// <see cref="TypeParser"/> produces this description for column definitions and casts.
/// It also retains a maximum text length when one is specified, as in <c>VARCHAR(50)</c>.
/// </remarks>
/// <param name="ClrType">The CLR type.</param>
/// <param name="MaxLength">For text, the longest value allowed; -1 for no limit, and for other types.</param>
internal sealed record ColumnType(Type ClrType, int MaxLength);
