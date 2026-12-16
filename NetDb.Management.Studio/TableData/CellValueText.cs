using System.Globalization;
using Provident.Foundations.Common;

namespace NetDb.Management.Studio.TableData;

/// <summary>
/// Turns the values of a table's cells into the text the data grid shows and edits, and the text back into values.
/// </summary>
internal static class CellValueText
{
    #region Public Methods / Functions
    /// <summary>
    /// Gets a value indicating whether the grid can edit values of a type.
    /// </summary>
    /// <param name="type">The .NET type.</param>
    /// <returns>True when the type can be shown as text and read back.</returns>
    public static bool IsSupported(Type type) =>
        type == typeof(string) || type == typeof(int) || type == typeof(long) || type == typeof(short) || type == typeof(byte)
        || type == typeof(decimal) || type == typeof(float) || type == typeof(double) || type == typeof(bool)
        || type == typeof(DateTime) || type == typeof(DateOnly) || type == typeof(Time) || type == typeof(Guid);

    /// <summary>
    /// Writes a value as the text the grid shows.
    /// </summary>
    /// <param name="value">The value; null or DBNull for NULL.</param>
    /// <returns>The text; an empty string for NULL.</returns>
    public static string Format(object? value) => value switch
    {
        null or DBNull => string.Empty,
        string text => text,
        bool flag => flag ? "true" : "false",
        DateTime dt => dt.ToString("yyyy-MM-dd HH:mm:ss.FFFFFFF", CultureInfo.InvariantCulture),
        DateOnly date => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        Time time => string.Create(CultureInfo.InvariantCulture, $"{time.Hour:D2}:{time.Minute:D2}:{time.Second:D2}"),
        float f => f.ToString("R", CultureInfo.InvariantCulture),
        double d => d.ToString("R", CultureInfo.InvariantCulture),
        byte[] bytes => $"(binary, {bytes.Length:N0} bytes)",
        IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
        _ => Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty,
    };

    /// <summary>
    /// Reads the text a user typed into a cell.
    /// </summary>
    /// <param name="type">The column's .NET type.</param>
    /// <param name="text">The text typed; null or empty for no value.</param>
    /// <param name="value">Receives the value; null for NULL.</param>
    /// <param name="error">Receives what is wrong with the text.</param>
    /// <returns>True when the text is empty or a valid value of the type.</returns>
    /// <remarks>
    /// An empty text is NULL for every type except text, where it is an empty string. Typing NULL in capitals is not
    /// treated as NULL for text, because it may be a real value; use the Set to NULL command for that.
    /// </remarks>
    public static bool TryParse(Type type, string? text, out object? value, out string? error)
    {
        value = null;
        error = null;
        if (type == typeof(string))
        {
            value = text;
            return true;
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }

        string trimmed = text.Trim();
        CultureInfo invariant = CultureInfo.InvariantCulture;
        bool ok;
        if (type == typeof(int))
        {
            ok = Assign(int.TryParse(trimmed, NumberStyles.Integer, invariant, out int i), i, out value);
        }
        else if (type == typeof(long))
        {
            ok = Assign(long.TryParse(trimmed, NumberStyles.Integer, invariant, out long l), l, out value);
        }
        else if (type == typeof(short))
        {
            ok = Assign(short.TryParse(trimmed, NumberStyles.Integer, invariant, out short s), s, out value);
        }
        else if (type == typeof(byte))
        {
            ok = Assign(byte.TryParse(trimmed, NumberStyles.Integer, invariant, out byte b), b, out value);
        }
        else if (type == typeof(decimal))
        {
            ok = Assign(decimal.TryParse(trimmed, NumberStyles.Number, invariant, out decimal m), m, out value);
        }
        else if (type == typeof(float))
        {
            ok = Assign(float.TryParse(trimmed, NumberStyles.Float, invariant, out float f) && float.IsFinite(f), f, out value);
        }
        else if (type == typeof(double))
        {
            ok = Assign(double.TryParse(trimmed, NumberStyles.Float, invariant, out double d) && double.IsFinite(d), d, out value);
        }
        else if (type == typeof(bool))
        {
            ok = TryParseBool(trimmed, out bool flag);
            value = ok ? flag : null;
        }
        else if (type == typeof(DateTime))
        {
            ok = Assign(DateTime.TryParse(trimmed, invariant, DateTimeStyles.None, out DateTime dt), dt, out value);
        }
        else if (type == typeof(DateOnly))
        {
            ok = Assign(DateOnly.TryParse(trimmed, invariant, DateTimeStyles.None, out DateOnly date), date, out value);
        }
        else if (type == typeof(Time))
        {
            ok = Assign(Time.TryParse(trimmed, out Time time), time, out value);
        }
        else if (type == typeof(Guid))
        {
            ok = Assign(Guid.TryParse(trimmed, out Guid guid), guid, out value);
        }
        else
        {
            error = $"Values of type {type.Name} cannot be edited here.";
            return false;
        }

        if (!ok)
        {
            error = $"'{text}' is not a valid {Describe(type)} value.";
        }

        return ok;
    }

    /// <summary>
    /// Names a type in plain language, for messages and hints.
    /// </summary>
    /// <param name="type">The .NET type.</param>
    /// <returns>The plain-language name.</returns>
    public static string Describe(Type type) =>
        type == typeof(string) ? "text"
        : type == typeof(bool) ? "yes/no"
        : type == typeof(DateTime) ? "date and time"
        : type == typeof(DateOnly) ? "date"
        : type == typeof(Time) ? "time"
        : type == typeof(Guid) ? "GUID"
        : type == typeof(decimal) || type == typeof(float) || type == typeof(double) ? "number"
        : type == typeof(int) || type == typeof(long) || type == typeof(short) || type == typeof(byte) ? "whole number"
        : type.Name;

    /// <summary>
    /// Compares two cell values the way the grid tells whether a cell changed.
    /// </summary>
    /// <param name="left">The first value.</param>
    /// <param name="right">The second value.</param>
    /// <returns>True when both are NULL or both are equal.</returns>
    public static bool AreEqual(object? left, object? right)
    {
        left = left is DBNull ? null : left;
        right = right is DBNull ? null : right;
        if (left is null || right is null)
        {
            return left is null && right is null;
        }

        return left is byte[] a && right is byte[] b ? a.AsSpan().SequenceEqual(b) : left.Equals(right);
    }
    #endregion

    #region Private Methods / Functions
    private static bool Assign<T>(bool ok, T parsed, out object? value)
    {
        value = ok ? parsed : null;
        return ok;
    }

    private static bool TryParseBool(string value, out bool flag)
    {
        switch (value.ToLowerInvariant())
        {
            case "1" or "true" or "yes" or "y" or "t":
                flag = true;
                return true;
            case "0" or "false" or "no" or "n" or "f":
                flag = false;
                return true;
            default:
                flag = false;
                return false;
        }
    }
    #endregion
}
