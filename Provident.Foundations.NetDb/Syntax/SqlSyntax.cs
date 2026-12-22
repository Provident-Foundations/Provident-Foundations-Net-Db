using System.Globalization;

namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// Provides SQL syntax validation and token classification without executing a script.
/// </summary>
/// <remarks>
/// Use <see cref="Validate"/> to parse a complete script, or <see cref="Tokenize"/> to
/// obtain source spans for editor features such as syntax highlighting. Tokenization also
/// accepts incomplete text, whereas validation reports malformed or unsupported syntax.
/// Neither operation looks up database objects or changes database state.
/// </remarks>
public static class SqlSyntax
{
    private static readonly HashSet<string> HighlightKeywords = new(StringComparer.OrdinalIgnoreCase)
    {
        SyntaxConstants.Keywords.Action, SyntaxConstants.Keywords.Add, SyntaxConstants.Keywords.All, SyntaxConstants.Keywords.Alter,
        SyntaxConstants.Keywords.And, SyntaxConstants.Keywords.As, SyntaxConstants.Keywords.Asc, SyntaxConstants.Keywords.Between,
        SyntaxConstants.Keywords.By, SyntaxConstants.Keywords.Cascade, SyntaxConstants.Keywords.Case, SyntaxConstants.Keywords.Cast,
        SyntaxConstants.Keywords.Check, SyntaxConstants.Keywords.Clustered, SyntaxConstants.Keywords.Column, SyntaxConstants.Keywords.Comment,
        SyntaxConstants.Keywords.Concurrently, SyntaxConstants.Keywords.Constraint, SyntaxConstants.Keywords.Create, SyntaxConstants.Keywords.Cross,
        SyntaxConstants.Keywords.Data, SyntaxConstants.Keywords.Default, SyntaxConstants.Keywords.Delete, SyntaxConstants.Keywords.Desc,
        SyntaxConstants.Keywords.Distinct, SyntaxConstants.Keywords.Drop, SyntaxConstants.Keywords.Else, SyntaxConstants.Keywords.End,
        SyntaxConstants.Keywords.Escape, SyntaxConstants.Keywords.Except, SyntaxConstants.Keywords.Exists, SyntaxConstants.Keywords.False,
        SyntaxConstants.Keywords.Fetch, SyntaxConstants.Keywords.First, SyntaxConstants.Keywords.Foreign, SyntaxConstants.Keywords.From,
        SyntaxConstants.Keywords.Full, SyntaxConstants.Keywords.Go, SyntaxConstants.Keywords.Group, SyntaxConstants.Keywords.Having,
        SyntaxConstants.Keywords.Identity, SyntaxConstants.Keywords.If, SyntaxConstants.Keywords.Ilike, SyntaxConstants.Keywords.In,
        SyntaxConstants.Keywords.Include, SyntaxConstants.Keywords.Index, SyntaxConstants.Keywords.Inner, SyntaxConstants.Keywords.Insert,
        SyntaxConstants.Keywords.Intersect, SyntaxConstants.Keywords.Into, SyntaxConstants.Keywords.Is, SyntaxConstants.Keywords.Join,
        SyntaxConstants.Keywords.Key, SyntaxConstants.Keywords.Last, SyntaxConstants.Keywords.Left, SyntaxConstants.Keywords.Like,
        SyntaxConstants.Keywords.Limit, SyntaxConstants.Keywords.Next, SyntaxConstants.Keywords.No, SyntaxConstants.Keywords.Nonclustered,
        SyntaxConstants.Keywords.Not, SyntaxConstants.Keywords.Null, SyntaxConstants.Keywords.Nulls, SyntaxConstants.Keywords.Off,
        SyntaxConstants.Keywords.Offset, SyntaxConstants.Keywords.On, SyntaxConstants.Keywords.Only, SyntaxConstants.Keywords.Or,
        SyntaxConstants.Keywords.Order, SyntaxConstants.Keywords.Outer, SyntaxConstants.Keywords.Output, SyntaxConstants.Keywords.Primary,
        SyntaxConstants.Keywords.References, SyntaxConstants.Keywords.Rename, SyntaxConstants.Keywords.Restrict, SyntaxConstants.Keywords.Returning,
        SyntaxConstants.Keywords.Right, SyntaxConstants.Keywords.Row, SyntaxConstants.Keywords.Rows, SyntaxConstants.Keywords.Select,
        SyntaxConstants.Keywords.Set, SyntaxConstants.Keywords.Table, SyntaxConstants.Keywords.Tablespace, SyntaxConstants.Keywords.Then,
        SyntaxConstants.Keywords.To, SyntaxConstants.Keywords.Top, SyntaxConstants.Keywords.True, SyntaxConstants.Keywords.Truncate,
        SyntaxConstants.Keywords.Type, SyntaxConstants.Keywords.Union, SyntaxConstants.Keywords.Unique, SyntaxConstants.Keywords.Update,
        SyntaxConstants.Keywords.Using, SyntaxConstants.Keywords.Values, SyntaxConstants.Keywords.When, SyntaxConstants.Keywords.Where,
        SyntaxConstants.Keywords.With, SyntaxConstants.Keywords.Without, SyntaxConstants.Keywords.Zone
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
                int end = sql.IndexOf(SyntaxConstants.Tokens.BlockCommentEnd, i + 2, StringComparison.Ordinal);
                if (end < 0 && strict)
                {
                    throw new FormatException(string.Format(SyntaxConstants.Diagnostics.Line0UnterminatedComment, line));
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
                    throw new FormatException(string.Format(SyntaxConstants.Diagnostics.Line0Unterminated12, line, c, close));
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
