using System.Data;
using Provident.Foundations.NetDb.Syntax;

namespace Provident.Foundations.NetDb.Evaluation;

/// <summary>
/// The aggregates: COUNT, SUM, AVG, MIN and MAX.
/// </summary>
/// <remarks>
/// SUM of integers is a <see cref="long"/>; AVG of integers or decimals is a <see cref="decimal"/>;
/// COUNT is an <see cref="int"/>. Every aggregate but COUNT(*) skips NULLs, and every one but
/// COUNT is NULL over no values.
/// </remarks>
internal static class Aggregates
{
    /// <summary>
    /// Compiles an aggregate over the rows of a group.
    /// </summary>
    /// <param name="name">COUNT, SUM, AVG, MIN or MAX.</param>
    /// <param name="argument">The value to aggregate; null for COUNT(*), which counts rows.</param>
    /// <param name="distinct">True to aggregate each distinct value once.</param>
    /// <returns>
    /// The compiled aggregate.
    /// </returns>
    public static Evaluator Bind(string name, Evaluator? argument, bool distinct)
    {
        if (argument is null)
        {
            return g => g.Length;
        }

        return g =>
        {
            DataRow[] one = new DataRow[1];
            List<object> values = new List<object>(g.Length);
            foreach (DataRow row in g)
            {
                one[0] = row;
                if (argument(one) is { } value)
                {
                    values.Add(value);
                }
            }
            List<object> set = distinct ? values.Distinct(SqlValues.ValueComparer).ToList() : values;
            if (name == "COUNT")
            {
                return set.Count;
            }

            if (set.Count == 0)
            {
                return null;
            }

            if (name is "MIN" or "MAX")
            {
                return set.Aggregate((x, y) => (SqlValues.Compare(x, y) <= 0) == (name == "MIN") ? x : y);
            }

            // Starting from a zero of the widest kind makes integer sums longs and float sums doubles.
            object first = SqlValues.Numeric(set[0], 0);
            // Each zero is boxed on its own: as one conditional, C# would make the long zero a decimal.
            object zero = first is double or float ? 0.0 : first is decimal ? 0m : (object)0L;
            object sum = set.Aggregate(zero, (total, v) => SqlValues.Arithmetic(BinaryOperator.Add, total, v)!);
            return name == "SUM" ? sum : sum is double d ? d / set.Count : SqlValues.ToDecimal(sum) / set.Count;
        };
    }
}
