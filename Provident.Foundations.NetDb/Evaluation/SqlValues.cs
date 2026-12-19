using System.Globalization;
using Provident.Foundations.Common;
using Provident.Foundations.NetDb.Syntax;

namespace Provident.Foundations.NetDb.Evaluation;

/// <summary>
/// The rules by which SQL values are compared, converted and combined.
/// </summary>
/// <remarks>
/// SQL NULL is null; any other value is the stored CLR value. Logic is three-valued: a comparison
/// with NULL is NULL (unknown), and a condition holds only when it is true. Text compares ordinally
/// without regard to case, as the tables' unique keys do. Numbers of different types compare by
/// value, and text compared with another type is first converted to that type. Integer arithmetic
/// is checked and integer division truncates; + joins two strings, as in SQL Server, and || joins
/// any two values, as in PostgreSQL.
/// </remarks>
internal static class SqlValues
{
    /// <summary>
    /// The boxed true, shared so that conditions do not allocate.
    /// </summary>
    public static readonly object True = true;

    /// <summary>
    /// The boxed false, shared so that conditions do not allocate.
    /// </summary>
    public static readonly object False = false;

    /// <summary>
    /// Compares single values as GROUP BY and DISTINCT do: NULL equals NULL, and otherwise by <see cref="Compare"/>.
    /// </summary>
    public static readonly IEqualityComparer<object> ValueComparer = EqualityComparer<object>.Create(Equal, Hash);

    /// <summary>
    /// Compares rows of values, such as GROUP BY keys, item by item as <see cref="ValueComparer"/> does.
    /// </summary>
    public static readonly IEqualityComparer<object?[]> KeyComparer = EqualityComparer<object?[]>.Create(
        (x, y) => x!.Length == y!.Length && x.Zip(y).All(pair => Equal(pair.First, pair.Second)),
        key =>
        {
            HashCode hash = new HashCode();
            foreach (object? value in key)
            {
                hash.Add(Hash(value));
            }

            return hash.ToHashCode();
        });

    /// <summary>
    /// Tells whether a value makes a condition hold.
    /// </summary>
    /// <param name="value">The condition's value.</param>
    /// <returns>
    /// True only for true; false for false and NULL.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// <paramref name="value"/> is neither true, false nor NULL.
    /// </exception>
    public static bool IsTrue(object? value) => Truth(value) == true;

    /// <summary>
    /// Reads a value as a condition.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>
    /// True, false, or null for NULL.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The value is not a boolean.
    /// </exception>
    public static bool? Truth(object? value) => value switch
    {
        null => null,
        bool b => b,
        _ => throw new InvalidOperationException($"Expected true or false but found '{Text(value)}'."),
    };

    /// <summary>
    /// Three-valued AND, reading the right side only when the left is not false.
    /// </summary>
    /// <param name="left">The left condition.</param>
    /// <param name="right">Gives the right condition.</param>
    /// <returns>
    /// True, false or null.
    /// </returns>
    public static object? And(bool? left, Func<bool?> right)
    {
        if (left == false)
        {
            return False;
        }

        bool? r = right();
        return r == false ? False : left is null || r is null ? null : True;
    }

    /// <summary>
    /// Three-valued OR, reading the right side only when the left is not true.
    /// </summary>
    /// <param name="left">The left condition.</param>
    /// <param name="right">Gives the right condition.</param>
    /// <returns>
    /// True, false or null.
    /// </returns>
    public static object? Or(bool? left, Func<bool?> right)
    {
        if (left == true)
        {
            return True;
        }

        bool? r = right();
        return r == true ? True : left is null || r is null ? null : False;
    }

    /// <summary>
    /// Three-valued NOT.
    /// </summary>
    /// <param name="value">The condition.</param>
    /// <returns>
    /// Its negation, or null for null.
    /// </returns>
    public static object? Not(object? value) => Truth(value) is bool b ? b ? False : True : null;

    /// <summary>
    /// Turns a stored value into an expression value: <see cref="DBNull"/> becomes null.
    /// </summary>
    /// <param name="value">The stored value.</param>
    /// <returns>
    /// The value, or null.
    /// </returns>
    public static object? Value(object value) => value is DBNull ? null : value;

    /// <summary>
    /// Compares two values that are not NULL.
    /// </summary>
    /// <param name="a">One value.</param>
    /// <param name="b">The other.</param>
    /// <returns>
    /// Less than zero, zero or more than zero as <paramref name="a"/> sorts before, with or after <paramref name="b"/>.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The values cannot be compared, or text does not convert to the other value's type.
    /// </exception>
    public static int Compare(object a, object b)
    {
        if (a is string x && b is string y)
        {
            return string.Compare(x, y, StringComparison.OrdinalIgnoreCase);
        }

        if (IsNumber(a) && IsNumber(b))
        {
            return a.GetType() == b.GetType() ? ((IComparable)a).CompareTo(b)
                : a is double or float || b is double or float ? ToDouble(a).CompareTo(ToDouble(b))
                : ToDecimal(a).CompareTo(ToDecimal(b));
        }

        if (a.GetType() == b.GetType())
        {
            return a is IComparable comparable ? comparable.CompareTo(b) : throw Incomparable(a, b);
        }

        if (a is DateOnly leftDate && b is DateTime rightDateTime)
        {
            return leftDate.ToDateTime(TimeOnly.MinValue).CompareTo(rightDateTime);
        }

        if (a is DateTime leftDateTime && b is DateOnly rightDate)
        {
            return leftDateTime.CompareTo(rightDate.ToDateTime(TimeOnly.MinValue));
        }

        if (a is string)
        {
            return Compare(Towards(a, b), b);
        }

        if (b is string)
        {
            return Compare(a, Towards(b, a));
        }

        if (a is bool && IsNumber(b))
        {
            return Compare(a, To(b, typeof(bool)));
        }

        if (b is bool && IsNumber(a))
        {
            return Compare(To(a, typeof(bool)), b);
        }

        throw Incomparable(a, b);
    }

    /// <summary>
    /// Compares two values with a comparison operator.
    /// </summary>
    /// <param name="op">One of the comparison operators, <see cref="BinaryOperator.Equal"/> to <see cref="BinaryOperator.GreaterOrEqual"/>.</param>
    /// <param name="a">The left value, or null.</param>
    /// <param name="b">The right value, or null.</param>
    /// <returns>
    /// True, false, or null when either value is null.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The values cannot be compared.
    /// </exception>
    public static object? Comparison(BinaryOperator op, object? a, object? b)
    {
        if (a is null || b is null)
        {
            return null;
        }

        int c = Compare(a, b);
        bool holds = op switch
        {
            BinaryOperator.Equal => c == 0,
            BinaryOperator.NotEqual => c != 0,
            BinaryOperator.Less => c < 0,
            BinaryOperator.LessOrEqual => c <= 0,
            BinaryOperator.Greater => c > 0,
            BinaryOperator.GreaterOrEqual => c >= 0,
            _ => throw new ArgumentOutOfRangeException(nameof(op), op, "Not a comparison."),
        };
        return holds ? True : False;
    }

    /// <summary>
    /// Combines two values with an arithmetic operator or ||.
    /// </summary>
    /// <param name="op">One of the arithmetic operators, <see cref="BinaryOperator.Add"/> to <see cref="BinaryOperator.Concatenate"/>.</param>
    /// <param name="a">The left value, or null.</param>
    /// <param name="b">The right value, or null.</param>
    /// <returns>
    /// The result, or null when either value is null. A number added to a date adds days.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The values are not numbers, or text does not convert to one.
    /// </exception>
    /// <exception cref="ArithmeticException">
    /// The result overflows, or a division is by zero.
    /// </exception>
    public static object? Arithmetic(BinaryOperator op, object? a, object? b)
    {
        if (a is null || b is null)
        {
            return null;
        }

        if (op == BinaryOperator.Concatenate)
        {
            return Text(a) + Text(b);
        }

        if (a is string s && b is string t)
        {
            return op == BinaryOperator.Add ? s + t : throw new InvalidOperationException($"Operator {Symbol(op)} cannot be applied to text.");
        }

        if (a is DateTime date && op is BinaryOperator.Add or BinaryOperator.Subtract && IsNumber(b))
        {
            return date.AddDays(op == BinaryOperator.Add ? ToDouble(b) : -ToDouble(b));
        }

        if (a is DateOnly dateOnly && op is BinaryOperator.Add or BinaryOperator.Subtract && IsNumber(b))
        {
            if (b is double or float)
            {
                double days = ToDouble(b);
                if (!double.IsFinite(days) || days != System.Math.Truncate(days))
                {
                    throw new InvalidOperationException("A DATE can only be adjusted by a whole number of days.");
                }

                return dateOnly.AddDays(checked((int)(op == BinaryOperator.Add ? days : -days)));
            }

            decimal wholeDays = ToDecimal(b);
            if (wholeDays != System.Math.Truncate(wholeDays))
            {
                throw new InvalidOperationException("A DATE can only be adjusted by a whole number of days.");
            }

            return dateOnly.AddDays(checked((int)(op == BinaryOperator.Add ? wholeDays : -wholeDays)));
        }

        a = Numeric(a, b);
        b = Numeric(b, a);
        if (a is double or float || b is double or float)
        {
            double x = ToDouble(a), y = ToDouble(b);
            if (op is BinaryOperator.Divide or BinaryOperator.Modulo && y == 0)
            {
                throw new DivideByZeroException();
            }

            return op switch
            {
                BinaryOperator.Add => x + y,
                BinaryOperator.Subtract => x - y,
                BinaryOperator.Multiply => x * y,
                BinaryOperator.Divide => x / y,
                _ => x % y,
            };
        }
        if (a is decimal || b is decimal)
        {
            decimal x = ToDecimal(a), y = ToDecimal(b);
            return op switch
            {
                BinaryOperator.Add => x + y,
                BinaryOperator.Subtract => x - y,
                BinaryOperator.Multiply => x * y,
                BinaryOperator.Divide => x / y,
                _ => x % y,
            };
        }
        if (a is int or short or byte or sbyte or ushort && b is int or short or byte or sbyte or ushort)
        {
            int x = Convert.ToInt32(a, CultureInfo.InvariantCulture), y = Convert.ToInt32(b, CultureInfo.InvariantCulture);
            return op switch
            {
                BinaryOperator.Add => checked(x + y),
                BinaryOperator.Subtract => checked(x - y),
                BinaryOperator.Multiply => checked(x * y),
                BinaryOperator.Divide => x / y,
                _ => x % y,
            };
        }
        {
            long x = Convert.ToInt64(a, CultureInfo.InvariantCulture), y = Convert.ToInt64(b, CultureInfo.InvariantCulture);
            return op switch
            {
                BinaryOperator.Add => checked(x + y),
                BinaryOperator.Subtract => checked(x - y),
                BinaryOperator.Multiply => checked(x * y),
                BinaryOperator.Divide => x / y,
                _ => x % y,
            };
        }
    }

    /// <summary>
    /// Converts a value for a CAST, as SQL does: numbers become integers by truncation, and text
    /// longer than <paramref name="maxLength"/> is cut short.
    /// </summary>
    /// <param name="value">The value, or null.</param>
    /// <param name="type">The target type.</param>
    /// <param name="maxLength">For text, the longest result; -1 for no limit.</param>
    /// <returns>
    /// The converted value, or null.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The value does not convert.
    /// </exception>
    public static object? Cast(object? value, Type type, int maxLength = -1)
    {
        if (value is null)
        {
            return null;
        }

        if (type == typeof(string))
        {
            string text = Text(value);
            return maxLength >= 0 && text.Length > maxLength ? text[..maxLength] : text;
        }
        if (value is decimal or double or float && Type.GetTypeCode(type) is >= TypeCode.SByte and <= TypeCode.UInt64)
        {
            value = value is decimal m ? System.Math.Truncate(m) : System.Math.Truncate(ToDouble(value));
        }

        return To(value, type);
    }

    /// <summary>
    /// Converts a value to a column type, as SQL does: '1' and '0' are booleans too, and values
    /// become text as <see cref="Text"/> writes them.
    /// </summary>
    /// <param name="value">The value; <see cref="DBNull"/> passes through.</param>
    /// <param name="type">The target type.</param>
    /// <returns>
    /// The converted value.
    /// </returns>
    /// <exception cref="FormatException">
    /// The value does not parse as <paramref name="type"/>.
    /// </exception>
    /// <exception cref="InvalidCastException">
    /// There is no conversion to <paramref name="type"/>.
    /// </exception>
    /// <exception cref="OverflowException">
    /// The value is out of range for <paramref name="type"/>.
    /// </exception>
    public static object ConvertValue(object value, Type type)
    {
        if (value is DBNull || value.GetType() == type)
        {
            return value;
        }

        if (type == typeof(string))
        {
            return Text(value);
        }

        if (type == typeof(bool) && value is "0" or "1")
        {
            return value is "1";
        }

        if (type == typeof(Guid))
        {
            return value is string text ? Guid.Parse(text) : throw new InvalidCastException();
        }

        if (type == typeof(DateOnly))
        {
            return value switch
            {
                DateTime date => DateOnly.FromDateTime(date),
                string text => DateOnly.Parse(text, CultureInfo.InvariantCulture),
                _ => throw new InvalidCastException(),
            };
        }

        if (type == typeof(DateTime) && value is DateOnly dateOnly)
        {
            return dateOnly.ToDateTime(TimeOnly.MinValue);
        }

        if (type == typeof(Time))
        {
            TimeSpan time = value switch
            {
                string text when TimeOnly.TryParseExact(text, ["H:mm", "HH:mm", "H:mm:ss", "HH:mm:ss"], CultureInfo.InvariantCulture, DateTimeStyles.None, out TimeOnly parsed)
                    && int.TryParse(text.AsSpan(0, text.IndexOf(':')), NumberStyles.None, CultureInfo.InvariantCulture, out int hour) && hour < 24 => parsed.ToTimeSpan(),
                string => throw new FormatException("Expected a time in HH:mm or HH:mm:ss format within one day."),
                TimeSpan span => span,
                TimeOnly timeOnly => timeOnly.ToTimeSpan(),
                DateTime date => date.TimeOfDay,
                _ => throw new InvalidCastException(),
            };
            if (time < TimeSpan.Zero || time >= TimeSpan.FromDays(1) || time.Ticks % TimeSpan.TicksPerSecond != 0)
            {
                throw new FormatException("A time must be within one day and have whole-second precision.");
            }

            return new Time((int)time.TotalSeconds);
        }

        return Convert.ChangeType(value, type, CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Converts a value, turning failure into an error that names it.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <param name="type">The target type.</param>
    /// <returns>
    /// The converted value.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The value does not convert.
    /// </exception>
    public static object To(object value, Type type)
    {
        try
        {
            return ConvertValue(value, type);
        }
        catch (Exception e) when (e is FormatException or InvalidCastException or OverflowException)
        {
            throw new InvalidOperationException($"'{Text(value)}' cannot be converted to {type.Name}.", e);
        }
    }

    /// <summary>
    /// Writes a value as text: booleans as 1 and 0, dates as <c>yyyy-MM-dd</c>, timestamps as
    /// <c>yyyy-MM-dd HH:mm:ss.fffffff</c> without trailing zeros, and numbers in the invariant culture.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>
    /// The text.
    /// </returns>
    public static string Text(object value) => value switch
    {
        string s => s,
        bool b => b ? "1" : "0",
        DateOnly d => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        DateTime d => d.ToString("yyyy-MM-dd HH:mm:ss.FFFFFFF", CultureInfo.InvariantCulture),
        Time t => string.Create(CultureInfo.InvariantCulture, $"{t.Hour:D2}:{t.Minute:D2}:{t.Second:D2}"),
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString() ?? "",
    };

    /// <summary>
    /// Makes a value a number for arithmetic: text converts, and booleans are 1 and 0.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <param name="other">The other operand, whose type text converts towards.</param>
    /// <returns>
    /// The number.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The value is not a number and does not convert to one.
    /// </exception>
    public static object Numeric(object value, object other) => value switch
    {
        _ when IsNumber(value) => value,
        bool b => b ? 1 : 0,
        string => Towards(value, IsNumber(other) ? other : 0m),
        _ => throw new InvalidOperationException($"Expected a number but found {value.GetType().Name} '{Text(value)}'."),
    };

    /// <summary>
    /// Tells whether a value is a number of any CLR numeric type.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>
    /// True for integers, decimals and floating-point numbers.
    /// </returns>
    public static bool IsNumber(object value) =>
        value is int or long or short or byte or sbyte or ushort or uint or ulong or decimal or double or float;

    /// <summary>
    /// Converts a number to <see cref="double"/>.
    /// </summary>
    /// <param name="value">The number.</param>
    /// <returns>
    /// The value.
    /// </returns>
    public static double ToDouble(object value) => Convert.ToDouble(value, CultureInfo.InvariantCulture);

    /// <summary>
    /// Converts a number to <see cref="decimal"/>.
    /// </summary>
    /// <param name="value">The number.</param>
    /// <returns>
    /// The value.
    /// </returns>
    public static decimal ToDecimal(object value) => Convert.ToDecimal(value, CultureInfo.InvariantCulture);

    /// <summary>
    /// Converts text to the type of <paramref name="model"/>, or for a number to <see cref="double"/>
    /// or <see cref="decimal"/>, so that the two compare by value.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="model">The value it will be compared with or combined with.</param>
    /// <returns>
    /// The converted value.
    /// </returns>
    private static object Towards(object text, object model) =>
        To(text, !IsNumber(model) ? model.GetType() : model is double or float ? typeof(double) : typeof(decimal));

    /// <summary>
    /// Writes an arithmetic operator as SQL spells it, for messages.
    /// </summary>
    /// <param name="op">The operator.</param>
    /// <returns>
    /// Its symbol.
    /// </returns>
    private static string Symbol(BinaryOperator op) => op switch
    {
        BinaryOperator.Add => "+",
        BinaryOperator.Subtract => "-",
        BinaryOperator.Multiply => "*",
        BinaryOperator.Divide => "/",
        BinaryOperator.Modulo => "%",
        _ => op.ToString(),
    };

    /// <summary>
    /// Makes the error for two values that cannot be compared.
    /// </summary>
    /// <param name="a">One value.</param>
    /// <param name="b">The other.</param>
    /// <returns>
    /// The exception, for the caller to throw.
    /// </returns>
    private static InvalidOperationException Incomparable(object a, object b) =>
        new($"{a.GetType().Name} '{Text(a)}' cannot be compared with {b.GetType().Name} '{Text(b)}'.");

    /// <summary>
    /// Tells whether two values are the same for grouping: NULL matches NULL.
    /// </summary>
    /// <param name="a">One value, or null.</param>
    /// <param name="b">The other, or null.</param>
    /// <returns>
    /// True when they are the same.
    /// </returns>
    private static bool Equal(object? a, object? b) => a is null ? b is null : b is not null && Compare(a, b) == 0;

    /// <summary>
    /// Hashes a value consistently with <see cref="Equal"/>: text without regard to case, and
    /// numbers by value whatever their type.
    /// </summary>
    /// <param name="value">The value, or null.</param>
    /// <returns>
    /// The hash.
    /// </returns>
    private static int Hash(object? value) => value switch
    {
        null => 0,
        string s => StringComparer.OrdinalIgnoreCase.GetHashCode(s),
        DateOnly date => date.ToDateTime(TimeOnly.MinValue).GetHashCode(),
        _ when IsNumber(value) => ToDouble(value).GetHashCode(),
        _ => value.GetHashCode(),
    };
}
