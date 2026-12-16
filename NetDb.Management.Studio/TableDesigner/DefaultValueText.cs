using System.Globalization;
using Provident.Foundations.Common;

namespace NetDb.Management.Studio.TableDesigner;

/// <summary>
/// Turns the default value a user types into SQL, and a default read from a table back into text.
/// </summary>
/// <remarks>
/// A default is typed as the plain value, without quotes: <c>0</c>, <c>none</c>, <c>2026-01-31</c>.
/// Leaving it empty, or typing NULL, means there is no default.
/// </remarks>
public static class DefaultValueText
{
    #region Public Methods / Functions
    /// <summary>
    /// Checks a typed default and writes it as a SQL literal.
    /// </summary>
    /// <param name="type">The column's type.</param>
    /// <param name="text">The text typed.</param>
    /// <param name="literal">Receives the SQL literal, or null when there is no default.</param>
    /// <param name="error">Receives what is wrong with the text.</param>
    /// <returns>True when the text is empty or a valid value of the type.</returns>
    public static bool TryFormat(SqlTypeInfo type, string? text, out string? literal, out string? error)
    {
        literal = null;
        error = null;
        if (string.IsNullOrEmpty(text) || text.Trim().Equals("NULL", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        string value = type.ClrType == typeof(string) ? text : text.Trim();
        CultureInfo invariant = CultureInfo.InvariantCulture;
        Type clr = type.ClrType;
        bool ok;
        if (clr == typeof(string))
        {
            literal = SqlText.Text(value);
            ok = true;
        }
        else if (clr == typeof(long) && long.TryParse(value, NumberStyles.Integer, invariant, out long l))
        {
            literal = l.ToString(invariant);
            ok = true;
        }
        else if (clr == typeof(int) && int.TryParse(value, NumberStyles.Integer, invariant, out int i))
        {
            literal = i.ToString(invariant);
            ok = true;
        }
        else if (clr == typeof(short) && short.TryParse(value, NumberStyles.Integer, invariant, out short s))
        {
            literal = s.ToString(invariant);
            ok = true;
        }
        else if (clr == typeof(byte) && byte.TryParse(value, NumberStyles.Integer, invariant, out byte b))
        {
            literal = b.ToString(invariant);
            ok = true;
        }
        else if (clr == typeof(decimal) && decimal.TryParse(value, NumberStyles.Number, invariant, out decimal m))
        {
            literal = m.ToString(invariant);
            ok = true;
        }
        else if (clr == typeof(float) && float.TryParse(value, NumberStyles.Float, invariant, out float f) && float.IsFinite(f))
        {
            literal = f.ToString("R", invariant);
            ok = true;
        }
        else if (clr == typeof(double) && double.TryParse(value, NumberStyles.Float, invariant, out double d) && double.IsFinite(d))
        {
            literal = d.ToString("R", invariant);
            ok = true;
        }
        else if (clr == typeof(bool) && TryParseBool(value, out bool flag))
        {
            literal = flag ? "1" : "0";
            ok = true;
        }
        else if (clr == typeof(DateTime) && DateTime.TryParse(value, invariant, DateTimeStyles.None, out DateTime dt))
        {
            literal = SqlText.Text(dt.ToString("yyyy-MM-dd HH:mm:ss.FFFFFFF", invariant));
            ok = true;
        }
        else if (clr == typeof(DateOnly) && DateOnly.TryParse(value, invariant, DateTimeStyles.None, out DateOnly date))
        {
            literal = SqlText.Text(date.ToString("yyyy-MM-dd", invariant));
            ok = true;
        }
        else if (clr == typeof(Time) && Time.TryParse(value, out Time time))
        {
            literal = SqlText.Text(string.Create(invariant, $"{time.Hour:D2}:{time.Minute:D2}:{time.Second:D2}"));
            ok = true;
        }
        else if (clr == typeof(Guid) && Guid.TryParse(value, out Guid guid))
        {
            literal = SqlText.Text(guid.ToString("D", invariant));
            ok = true;
        }
        else
        {
            ok = false;
            error = $"'{text}' is not a valid {type.FriendlyName.ToLowerInvariant()} value.";
        }

        return ok;
    }

    /// <summary>
    /// Writes a default read from a column as the text a user would type.
    /// </summary>
    /// <param name="value">The column's default value.</param>
    /// <returns>The text, or null when the column has no default.</returns>
    public static string? FromValue(object? value) => value switch
    {
        null or DBNull => null,
        bool flag => flag ? "1" : "0",
        DateTime dt => dt.ToString("yyyy-MM-dd HH:mm:ss.FFFFFFF", CultureInfo.InvariantCulture),
        DateOnly date => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        Time time => string.Create(CultureInfo.InvariantCulture, $"{time.Hour:D2}:{time.Minute:D2}:{time.Second:D2}"),
        float f => f.ToString("R", CultureInfo.InvariantCulture),
        double d => d.ToString("R", CultureInfo.InvariantCulture),
        IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
        _ => Convert.ToString(value, CultureInfo.InvariantCulture),
    };
    #endregion

    #region Private Methods / Functions
    private static bool TryParseBool(string value, out bool flag)
    {
        switch (value.ToLowerInvariant())
        {
            case "1" or "true" or "yes" or "y":
                flag = true;
                return true;
            case "0" or "false" or "no" or "n":
                flag = false;
                return true;
            default:
                flag = false;
                return false;
        }
    }
    #endregion
}
