using Provident.Foundations.NetDb.Evaluation;
using Provident.Foundations.NetDb.Syntax;

namespace Provident.Foundations.NetDb.Execution;

/// <summary>
/// Turns the defaults written in column definitions into values.
/// </summary>
internal static class ColumnDefaults
{
    /// <summary>
    /// Converts a default as written into a value of its column's type.
    /// </summary>
    /// <param name="raw">The default as written: <c>'text'</c>, <c>-5</c>, <c>NULL</c>, ...</param>
    /// <param name="type">The column's type.</param>
    /// <param name="line">The line on which the default is written, for the error message.</param>
    /// <returns>
    /// The value, or <see cref="DBNull"/> for NULL.
    /// </returns>
    /// <exception cref="FormatException">
    /// The default is not a value of <paramref name="type"/>.
    /// </exception>
    public static object Convert(string raw, Type type, int line)
    {
        if (raw.Equals("NULL", StringComparison.OrdinalIgnoreCase))
        {
            return DBNull.Value;
        }

        try
        {
            return SqlValues.ConvertValue(SqlTokenReader.Unquote(raw), type);
        }
        catch (Exception e) when (e is FormatException or InvalidCastException or OverflowException)
        {
            throw new FormatException($"Line {line}: {raw} is not a valid {type.Name}.", e);
        }
    }
}
