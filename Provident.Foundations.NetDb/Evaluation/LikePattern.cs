using System.Text;
using System.Text.RegularExpressions;

namespace Provident.Foundations.NetDb.Evaluation;

/// <summary>
/// Translates LIKE patterns into regular expressions.
/// </summary>
internal static class LikePattern
{
    /// <summary>
    /// Translates a LIKE pattern into a regular expression that ignores case.
    /// </summary>
    /// <param name="pattern">The pattern: % for any run, _ for any character, [set] and [^set] for one of a set.</param>
    /// <param name="escape">The character that makes the next one literal, or null.</param>
    /// <returns>
    /// The regular expression, matching the whole text.
    /// </returns>
    public static Regex ToRegex(string pattern, string? escape)
    {
        StringBuilder re = new StringBuilder(@"\A");
        for (int i = 0; i < pattern.Length; i++)
        {
            char c = pattern[i];
            int close;
            if (escape is { Length: > 0 } && c == escape[0] && i + 1 < pattern.Length)
            {
                re.Append(Regex.Escape(pattern[++i].ToString()));
            }
            else if (c == '%')
            {
                re.Append(".*");
            }
            else if (c == '_')
            {
                re.Append('.');
            }
            else if (c == '[' && i + 2 <= pattern.Length && (close = pattern.IndexOf(']', i + 2)) > 0)
            {
                string set = pattern[(i + 1)..close];
                bool negated = set.StartsWith('^');
                re.Append('[').Append(negated ? "^" : "").Append((negated ? set[1..] : set).Replace(@"\", @"\\").Replace("[", @"\[")).Append(']');
                i = close;
            }
            else
            {
                re.Append(Regex.Escape(c.ToString()));
            }
        }
        return new Regex(re.Append(@"\z").ToString(), RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);
    }
}
