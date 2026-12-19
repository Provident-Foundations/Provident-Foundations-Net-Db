using System.Globalization;

namespace Provident.Foundations.NetDb.Syntax;

/// <summary>Classifies SQL text and checks scripts without executing them.</summary>
public static class SqlSyntax
{
    private static readonly HashSet<string> HighlightKeywords = new(StringComparer.OrdinalIgnoreCase)
    {
        "ACTION", "ADD", "ALL", "ALTER", "AND", "AS", "ASC", "BETWEEN", "BY", "CASCADE", "CASE", "CAST",
        "CHECK", "CLUSTERED", "COLUMN", "COMMENT", "CONCURRENTLY", "CONSTRAINT", "CREATE", "CROSS", "DATA",
        "DEFAULT", "DELETE", "DESC", "DISTINCT", "DROP", "ELSE", "END", "ESCAPE", "EXCEPT", "EXISTS", "FALSE",
        "FETCH", "FIRST", "FOREIGN", "FROM", "FULL", "GO", "GROUP", "HAVING", "IDENTITY", "IF", "ILIKE", "IN",
        "INCLUDE", "INDEX", "INNER", "INSERT", "INTERSECT", "INTO", "IS", "JOIN", "KEY", "LAST", "LEFT", "LIKE",
        "LIMIT", "NEXT", "NO", "NONCLUSTERED", "NOT", "NULL", "NULLS", "OFF", "OFFSET", "ON", "ONLY", "OR",
        "ORDER", "OUTER", "OUTPUT", "PRIMARY", "REFERENCES", "RENAME", "RESTRICT", "RETURNING", "RIGHT", "ROW",
        "ROWS", "SELECT", "SET", "TABLE", "TABLESPACE", "THEN", "TO", "TOP", "TRUE", "TRUNCATE", "TYPE", "UNION",
        "UNIQUE", "UPDATE", "USING", "VALUES", "WHEN", "WHERE", "WITH", "WITHOUT", "ZONE"
    };

    /// <summary>Parses a script without accessing or changing a database. Throws on invalid syntax.</summary>
    public static void Validate(string sql)
    {
        ArgumentNullException.ThrowIfNull(sql);
        ScriptParser.Parse(sql);
    }

    /// <summary>Returns source spans, including whitespace and incomplete strings or comments.</summary>
    public static IReadOnlyList<SqlSyntaxToken> Tokenize(string sql)
    {
        ArgumentNullException.ThrowIfNull(sql);
        return Scan(sql, false);
    }

    internal static List<SqlSyntaxToken> Scan(string sql, bool strict)
    {
        List<SqlSyntaxToken> tokens = [];
        int line = 1;
        for (int i = 0; i < sql.Length;)
        {
            int start = i;
            int startLine = line;
            char c = sql[i];
            SqlSyntaxKind kind;
            if (char.IsWhiteSpace(c))
            {
                do
                {
                    i++;
                } while (i < sql.Length && char.IsWhiteSpace(sql[i]));
                kind = SqlSyntaxKind.Whitespace;
            }
            else if (c == '-' && At(sql, i + 1, '-'))
            {
                int end = sql.IndexOf('\n', i);
                i = end < 0 ? sql.Length : end;
                kind = SqlSyntaxKind.Comment;
            }
            else if (c == '/' && At(sql, i + 1, '*'))
            {
                int end = sql.IndexOf("*/", i + 2, StringComparison.Ordinal);
                if (end < 0 && strict)
                {
                    throw new FormatException($"Line {line}: Unterminated /* comment.");
                }

                i = end < 0 ? sql.Length : end + 2;
                kind = SqlSyntaxKind.Comment;
            }
            else if (c is '[' or '"' or '\'')
            {
                char close = c == '[' ? ']' : c;
                bool closed = false;
                i++;
                while (i < sql.Length)
                {
                    if (sql[i++] != close)
                    {
                        continue;
                    }

                    if (At(sql, i, close))
                    {
                        i++;
                        continue;
                    }
                    closed = true;
                    break;
                }
                if (!closed && strict)
                {
                    throw new FormatException($"Line {line}: Unterminated {c}{close}.");
                }

                kind = c == '\'' ? SqlSyntaxKind.String : SqlSyntaxKind.Identifier;
            }
            else if (c is '(' or ')' or ',' or ';')
            {
                i++;
                kind = SqlSyntaxKind.Punctuation;
            }
            else if (c == ':' && At(sql, i + 1, ':'))
            {
                i += 2;
                kind = SqlSyntaxKind.Operator;
            }
            else if (IsOperator(c))
            {
                i += (c is '<' or '>' or '!' && At(sql, i + 1, '=')) || (c == '<' && At(sql, i + 1, '>')) || (c == '|' && At(sql, i + 1, '|')) ? 2 : 1;
                kind = SqlSyntaxKind.Operator;
            }
            else
            {
                while (i < sql.Length && !char.IsWhiteSpace(sql[i]) && sql[i] is not ('(' or ')' or ',' or ';' or '[' or '"' or '\'')
                       && !(sql[i] == ':' && At(sql, i + 1, ':'))
                       && !(IsOperator(sql[i]) && !(sql[i] is '+' or '-' && sql[i - 1] is 'e' or 'E' && (char.IsAsciiDigit(sql[start]) || sql[start] == '.'))))
                {
                    i++;
                }

                string word = sql[start..i];
                int next = i;
                while (next < sql.Length && char.IsWhiteSpace(sql[next]))
                {
                    next++;
                }

                kind = word.Length > 1 && word[0] is '@' or ':' or '$' ? SqlSyntaxKind.Parameter
                    : double.TryParse(word, NumberStyles.Float, CultureInfo.InvariantCulture, out _) ? SqlSyntaxKind.Number
                    : HighlightKeywords.Contains(word) ? SqlSyntaxKind.Keyword
                    : next < sql.Length && sql[next] == '(' ? SqlSyntaxKind.Function
                    : SqlSyntaxKind.Identifier;
            }
            tokens.Add(new SqlSyntaxToken(start, i - start, startLine, kind));
            line += sql.AsSpan(start, i - start).Count('\n');
        }
        return tokens;
    }

    private static bool At(string text, int index, char value) => index < text.Length && text[index] == value;
    private static bool IsOperator(char c) => c is '=' or '<' or '>' or '!' or '+' or '-' or '*' or '/' or '%' or '|';
}

/// <summary>The classification of a SQL source span.</summary>
public enum SqlSyntaxKind
{
    /// <summary>Whitespace.</summary>
    Whitespace,
    /// <summary>A line or block comment.</summary>
    Comment,
    /// <summary>A quoted string.</summary>
    String,
    /// <summary>A name, including a quoted name.</summary>
    Identifier,
    /// <summary>A SQL keyword.</summary>
    Keyword,
    /// <summary>A function-like call.</summary>
    Function,
    /// <summary>A number.</summary>
    Number,
    /// <summary>A parameter.</summary>
    Parameter,
    /// <summary>An operator.</summary>
    Operator,
    /// <summary>Punctuation.</summary>
    Punctuation
}

/// <summary>A UTF-16 source span and its one-based starting line.</summary>
/// <param name="Start">The zero-based UTF-16 offset.</param>
/// <param name="Length">The length in UTF-16 code units.</param>
/// <param name="Line">The one-based line number.</param>
/// <param name="Kind">The token category.</param>
public readonly record struct SqlSyntaxToken(int Start, int Length, int Line, SqlSyntaxKind Kind);
