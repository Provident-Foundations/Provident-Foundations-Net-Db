using Provident.Foundations.NetDb.Syntax;

namespace Provident.Foundations.NetDb.Evaluation;

/// <summary>
/// The scalar functions, by name and number of arguments.
/// </summary>
/// <remarks>
/// COALESCE, ISNULL, IFNULL, NVL, NULLIF, CONCAT, UPPER, LOWER, LEN, LENGTH, TRIM, LTRIM, RTRIM,
/// SUBSTRING, LEFT, RIGHT, REPLACE, CHARINDEX, ABS, ROUND, FLOOR, CEILING, YEAR, MONTH, DAY,
/// GETDATE, NOW, CURRENT_TIMESTAMP, CURRENT_DATE, GETUTCDATE, NEWID, and SCOPE_IDENTITY (also
/// @@IDENTITY, LASTVAL and LAST_INSERT_ROWID), which gives the identity of the row most recently
/// inserted by the same script. NOW, GETUTCDATE and SYSUTCDATETIME use UTC; GETDATE uses local time.
/// Each time function call is fixed when compiled, rather than evaluated separately for every row.
/// Other than COALESCE, ISNULL and CONCAT, a function of NULL is NULL.
/// </remarks>
internal static class ScalarFunctions
{
    /// <summary>
    /// Compiles a call of a scalar function.
    /// </summary>
    /// <param name="name">The function's name, upper case.</param>
    /// <param name="args">The compiled arguments.</param>
    /// <param name="lastIdentity">Gives the identity SCOPE_IDENTITY() returns, when the call runs.</param>
    /// <returns>
    /// The compiled call, or null when there is no such function taking that many arguments.
    /// </returns>
    public static Evaluator? Bind(string name, IReadOnlyList<Evaluator> args, Func<object?> lastIdentity)
    {
        int n = args.Count;
        switch (name)
        {
            case "COALESCE" when n >= 1:
            case "ISNULL" or "IFNULL" or "NVL" when n == 2:
                return g =>
                {
                    foreach (Evaluator arg in args)
                    {
                        if (arg(g) is { } value)
                        {
                            return value;
                        }
                    }

                    return null;
                };
            case "NULLIF" when n == 2:
                return g => args[0](g) is { } value && args[1](g) is { } other && SqlValues.Compare(value, other) == 0 ? null : args[0](g);
            case "CONCAT" when n >= 1:
                return g => string.Concat(args.Select(arg => arg(g) is { } value ? SqlValues.Text(value) : ""));
            case "GETDATE" or "SYSDATETIME" or "CURRENT_TIMESTAMP" or "LOCALTIMESTAMP" when n == 0:
                {
                    DateTime now = DateTime.Now;
                    return _ => now;
                }
            case "CURRENT_DATE" when n == 0:
                {
                    DateOnly today = DateOnly.FromDateTime(DateTime.Today);
                    return _ => today;
                }
            case "NOW" or "GETUTCDATE" or "SYSUTCDATETIME" when n == 0:
                {
                    DateTime now = DateTime.UtcNow;
                    return _ => now;
                }
            case "NEWID" or "GEN_RANDOM_UUID" when n == 0:
                return _ => Guid.NewGuid();
            case "SCOPE_IDENTITY" or "@@IDENTITY" or "LASTVAL" or "LAST_INSERT_ROWID" or "LAST_INSERT_ID" when n == 0:
                return _ => lastIdentity();
        }

        Func<object[], object?>? body = Strict(name, n);
        if (body is null)
        {
            return null;
        }

        return g =>
        {
            var values = new object[n];
            for (int i = 0; i < n; i++)
            {
                if (args[i](g) is { } value)
                {
                    values[i] = value;
                }
                else
                {
                    return null;
                }
            }

            return body(values);
        };
    }

    /// <summary>
    /// Finds a function that is NULL whenever an argument is.
    /// </summary>
    /// <param name="name">The function's name, upper case.</param>
    /// <param name="n">The number of arguments.</param>
    /// <returns>
    /// The function of the arguments' values, none of them NULL; or null when there is none.
    /// </returns>
    private static Func<object[], object?>? Strict(string name, int n) => (name, n) switch
    {
        ("UPPER" or "UCASE", 1) => v => SqlValues.Text(v[0]).ToUpperInvariant(),
        ("LOWER" or "LCASE", 1) => v => SqlValues.Text(v[0]).ToLowerInvariant(),
        ("LEN", 1) => v => SqlValues.Text(v[0]).TrimEnd(' ').Length,
        ("LENGTH" or "CHAR_LENGTH", 1) => v => SqlValues.Text(v[0]).Length,
        ("TRIM", 1) => v => SqlValues.Text(v[0]).Trim(' '),
        ("LTRIM", 1) => v => SqlValues.Text(v[0]).TrimStart(' '),
        ("RTRIM", 1) => v => SqlValues.Text(v[0]).TrimEnd(' '),
        ("SUBSTRING" or "SUBSTR", 2 or 3) => v => Substring(SqlValues.Text(v[0]), Int(v[1]), v.Length > 2 ? Int(v[2]) : int.MaxValue),
        ("LEFT", 2) => v => Substring(SqlValues.Text(v[0]), 1, Int(v[1])),
        ("RIGHT", 2) => v => SqlValues.Text(v[0]) is var s ? s[^System.Math.Clamp(Int(v[1]), 0, s.Length)..] : null,
        ("REPLACE", 3) => v => SqlValues.Text(v[1]) is { Length: > 0 } old
            ? SqlValues.Text(v[0]).Replace(old, SqlValues.Text(v[2]), StringComparison.OrdinalIgnoreCase)
            : SqlValues.Text(v[0]),
        ("CHARINDEX", 2 or 3) => v => SqlValues.Text(v[1]) is var s
            ? s.IndexOf(SqlValues.Text(v[0]), System.Math.Clamp((v.Length > 2 ? Int(v[2]) : 1) - 1, 0, s.Length), StringComparison.OrdinalIgnoreCase) + 1
            : null,
        ("ABS", 1) => v => SqlValues.Compare(v[0], 0) < 0 ? SqlValues.Arithmetic(BinaryOperator.Multiply, v[0], -1) : SqlValues.Numeric(v[0], 0),
        ("ROUND", 1 or 2) => v => Round(v[0], v.Length > 1 ? Int(v[1]) : 0),
        ("FLOOR", 1) => v => Whole(v[0], System.Math.Floor, System.Math.Floor),
        ("CEILING" or "CEIL", 1) => v => Whole(v[0], System.Math.Ceiling, System.Math.Ceiling),
        ("YEAR", 1) => v => Date(v[0]).Year,
        ("MONTH", 1) => v => Date(v[0]).Month,
        ("DAY", 1) => v => Date(v[0]).Day,
        _ => null,
    };

    /// <summary>
    /// SQL's SUBSTRING: <paramref name="start"/> counts from 1, and the part before the first
    /// character still uses up <paramref name="length"/>.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="start">The first character's position.</param>
    /// <param name="length">The number of characters.</param>
    /// <returns>
    /// The part of <paramref name="text"/> that the range covers.
    /// </returns>
    private static string Substring(string text, int start, int length)
    {
        long from = start - 1L, to = from + length;
        int first = (int)System.Math.Clamp(from, 0, text.Length);
        return text[first..(int)System.Math.Clamp(to, first, text.Length)];
    }

    /// <summary>
    /// Rounds a number half away from zero; negative <paramref name="digits"/> round to tens, hundreds and so on.
    /// </summary>
    /// <param name="value">The number.</param>
    /// <param name="digits">The digits to keep after the point.</param>
    /// <returns>
    /// The rounded number, of the same type.
    /// </returns>
    private static object Round(object value, int digits)
    {
        value = SqlValues.Numeric(value, 0);
        if (value is double or float)
        {
            double scale = System.Math.Pow(10, digits), r = System.Math.Round(SqlValues.ToDouble(value) * scale, MidpointRounding.AwayFromZero) / scale;
            return value is float ? (float)r : r;
        }
        decimal m = SqlValues.ToDecimal(value);
        decimal rounded = digits >= 0
            ? System.Math.Round(m, System.Math.Min(digits, 28), MidpointRounding.AwayFromZero)
            : System.Math.Round(m / (decimal)System.Math.Pow(10, -digits), MidpointRounding.AwayFromZero) * (decimal)System.Math.Pow(10, -digits);
        return value is decimal ? rounded : SqlValues.ConvertValue(rounded, value.GetType());
    }

    /// <summary>
    /// Applies FLOOR or CEILING; whole numbers pass through.
    /// </summary>
    /// <param name="value">The number.</param>
    /// <param name="m">The operation on decimals.</param>
    /// <param name="d">The operation on doubles.</param>
    /// <returns>
    /// The result, of the same type.
    /// </returns>
    private static object Whole(object value, Func<decimal, decimal> m, Func<double, double> d) => SqlValues.Numeric(value, 0) switch
    {
        decimal x => m(x),
        double x => d(x),
        float x => (float)d(x),
        var x => x,
    };

    /// <summary>
    /// Converts a function argument to <see cref="int"/>, truncating any fraction.
    /// </summary>
    /// <param name="value">The argument.</param>
    /// <returns>
    /// The value.
    /// </returns>
    private static int Int(object value) => (int)SqlValues.Cast(value, typeof(int))!;

    /// <summary>
    /// Converts a function argument to <see cref="DateTime"/>.
    /// </summary>
    /// <param name="value">The argument: a date, or text that parses as one.</param>
    /// <returns>
    /// The date.
    /// </returns>
    private static DateTime Date(object value) => (DateTime)SqlValues.To(value, typeof(DateTime));
}
