using System.Data;
using Provident.Foundations.NetDb.Evaluation;

namespace Provident.Foundations.NetDb.Schema;

/// <summary>
/// Converts values for storing in columns, checking that they fit.
/// </summary>
internal static class ColumnValues
{
    /// <summary>
    /// Converts a computed value for a column.
    /// </summary>
    /// <param name="value">The value, or null.</param>
    /// <param name="column">The column.</param>
    /// <returns>
    /// The value to store.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The value does not convert or is too long.
    /// </exception>
    public static object ForColumn(object? value, DataColumn column) =>
        Convert(value ?? DBNull.Value, column.DataType, column.MaxLength, $"The value for column '{column.ColumnName}'");

    /// <summary>
    /// Converts a value to a column type, and checks it fits.
    /// </summary>
    /// <param name="value">The value; <see cref="DBNull"/> passes through.</param>
    /// <param name="type">The target type.</param>
    /// <param name="maxLength">For strings, the longest value allowed; -1 for no limit.</param>
    /// <param name="what">What the value is, for the error message.</param>
    /// <returns>
    /// The converted value.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The value does not convert or is too long.
    /// </exception>
    public static object Convert(object value, Type type, int maxLength, string what)
    {
        object converted;
        try
        {
            converted = SqlValues.ConvertValue(value, type);
        }
        catch (Exception e) when (e is FormatException or InvalidCastException or OverflowException)
        {
            throw new InvalidOperationException($"{what}, '{value}', cannot be converted to {type.Name}.", e);
        }
        if (maxLength >= 0 && converted is string s && s.Length > maxLength)
        {
            throw new InvalidOperationException($"{what}, '{s}', is longer than {maxLength} characters.");
        }

        return converted;
    }
}
