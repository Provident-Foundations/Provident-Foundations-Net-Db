using System.Globalization;

namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// Splits SQL text into tokens and hands them out in order, with the small reading helpers that
/// every parser shares: names, name lists, aliases and argument lists.
/// </summary>
/// <remarks>
/// Tokens are punctuation (<c>( ) , ; ::</c>), operators (<c>= &lt;&gt; != &lt; &lt;= &gt; &gt;= + - * / % ||</c>),
/// quoted runs and bare words. A sign is always its own token, except inside a number's exponent
/// (<c>1e-5</c>); a word may hold dots (<c>dbo.t</c>, <c>1.5</c>) and starts a parameter with @, : or $.
/// Quoted runs keep their
/// delimiters so callers can tell <c>'text'</c> literals from <c>[name]</c> and <c>"name"</c>
/// identifiers; a doubled closing delimiter inside a run is an escape. Whitespace, <c>--</c> line
/// comments and <c>/* */</c> block comments are dropped.
/// Keyword tests ignore case and never match a quoted token, so <c>[NULL]</c> is a name, not a keyword.
/// Every token remembers its line, and each <see cref="FormatException"/> made by <see cref="Error"/>
/// names the line of the token where reading stopped.
/// </remarks>
internal sealed class SqlTokenReader
{
    /// <summary>
    /// Words that end an expression or a clause, so they are never taken as bare names or aliases.
    /// </summary>
    public static readonly HashSet<string> Keywords = new(StringComparer.OrdinalIgnoreCase)
    {
        "ALL", "AND", "AS", "ASC", "BETWEEN", "BY", "CROSS", "DEFAULT", "DESC", "DISTINCT", "ELSE", "END",
        "ESCAPE", "EXCEPT", "FETCH", "FROM", "FULL", "GROUP", "HAVING", "ILIKE", "IN", "INNER", "INTERSECT",
        "INTO", "IS", "JOIN", "LEFT", "LIKE", "LIMIT", "NOT", "NULLS", "OFFSET", "ON", "OR", "ORDER", "OUTER",
        "OUTPUT", "RETURNING", "RIGHT", "ROWS", "SET", "THEN", "UNION", "USING", "VALUES", "WHEN", "WHERE",
        "WITH", "ALTER", "COMMENT", "CREATE", "DELETE", "DROP", "GO", "INSERT", "SELECT", "TRUNCATE", "UPDATE",
    };

    private readonly List<string> tokens = [];
    private readonly List<int> lines = [];
    private int position;

    /// <summary>
    /// Tokenizes <paramref name="sql"/>.
    /// </summary>
    /// <param name="sql">The SQL text: any number of statements.</param>
    /// <exception cref="FormatException">
    /// A quoted run or block comment is not closed.
    /// </exception>
    public SqlTokenReader(string sql)
    {
        int line = 1;
        for (int i = 0; i < sql.Length;)
        {
            char c = sql[i];
            if (char.IsWhiteSpace(c))
            {
                line += c == '\n' ? 1 : 0;
                i++;
                continue;
            }

            if (c == '-' && At(sql, i + 1, '-'))
            {
                int eol = sql.IndexOf('\n', i);
                i = eol < 0 ? sql.Length : eol;
                continue;
            }

            int start = i;
            if (c == '/' && At(sql, i + 1, '*'))
            {
                int end = sql.IndexOf("*/", i + 2, StringComparison.Ordinal);
                if (end < 0)
                {
                    throw new FormatException($"Line {line}: Unterminated /* comment.");
                }

                i = end + 2;
                line += sql.AsSpan(start, i - start).Count('\n');
                continue;
            }

            char close = c switch { '[' => ']', '"' => '"', '\'' => '\'', _ => '\0' };
            if (close != '\0')
            {
                for (i++; ; i++)
                {
                    if (i >= sql.Length)
                    {
                        throw new FormatException($"Line {line}: Unterminated {c}{close}.");
                    }

                    if (sql[i] == close)
                    {
                        if (!At(sql, i + 1, close))
                        {
                            break;
                        }

                        i++;
                    }
                }
                i++;
            }
            else if (c is '(' or ')' or ',' or ';')
            {
                i++;
            }
            else if (c == ':' && At(sql, i + 1, ':'))
            {
                i += 2;
            }
            else if (IsOperatorChar(c))
            {
                i += (c is '<' or '>' or '!' && At(sql, i + 1, '=')) || (c == '<' && At(sql, i + 1, '>')) || (c == '|' && At(sql, i + 1, '|')) ? 2 : 1;
            }
            else
            {
                while (i < sql.Length && !char.IsWhiteSpace(sql[i]) && sql[i] is not ('(' or ')' or ',' or ';' or '[' or '"' or '\'')
                       && !(sql[i] == ':' && At(sql, i + 1, ':'))
                       && !(IsOperatorChar(sql[i]) && !(sql[i] is '+' or '-' && sql[i - 1] is 'e' or 'E' && (char.IsAsciiDigit(sql[start]) || sql[start] == '.'))))
                {
                    i++;
                }
            }

            tokens.Add(sql[start..i]);
            lines.Add(line);
            line += sql.AsSpan(start, i - start).Count('\n');
        }

        static bool At(string s, int at, char c) => at < s.Length && s[at] == c;
        static bool IsOperatorChar(char c) => c is '=' or '<' or '>' or '!' or '+' or '-' or '*' or '/' or '%' or '|';
    }

    /// <summary>
    /// The index of the next token. Setting it goes back, or forward, to a point already found.
    /// </summary>
    public int Position
    {
        get => position;
        set => position = value;
    }

    /// <summary>
    /// True when every token has been read.
    /// </summary>
    public bool AtEnd => position >= tokens.Count;

    /// <summary>
    /// The line of the next token, or of the last token once all have been read.
    /// </summary>
    public int Line => lines.Count == 0 ? 1 : lines[System.Math.Min(position, lines.Count - 1)];

    /// <summary>
    /// Returns a token without reading it.
    /// </summary>
    /// <param name="ahead">How far past the next token to look; 0 is the next token.</param>
    /// <returns>
    /// The token, or an empty string past the end.
    /// </returns>
    public string Peek(int ahead = 0) => position + ahead < tokens.Count ? tokens[position + ahead] : "";

    /// <summary>
    /// Tells whether a token is <paramref name="word"/>, ignoring case, without reading it.
    /// </summary>
    /// <param name="word">The keyword or punctuation.</param>
    /// <param name="ahead">How far past the next token to look; 0 is the next token.</param>
    /// <returns>
    /// True when the token matches.
    /// </returns>
    public bool PeekIs(string word, int ahead = 0) => Peek(ahead).Equals(word, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Reads the next token.
    /// </summary>
    /// <returns>
    /// The token.
    /// </returns>
    /// <exception cref="FormatException">
    /// Every token has been read.
    /// </exception>
    public string Next() => position < tokens.Count ? tokens[position++] : throw Error("Unexpected end of statement.");

    /// <summary>
    /// Reads <paramref name="words"/> if the next tokens are exactly those, ignoring case.
    /// </summary>
    /// <param name="words">The keywords, in order.</param>
    /// <returns>
    /// True, with all of them read, when they all match; otherwise false, with none read.
    /// </returns>
    public bool Accept(params string[] words)
    {
        for (int k = 0; k < words.Length; k++)
        {
            if (!PeekIs(words[k], k))
            {
                return false;
            }
        }

        position += words.Length;
        return true;
    }

    /// <summary>
    /// Reads <paramref name="words"/>, which must come next, in order.
    /// </summary>
    /// <param name="words">The keywords or punctuation.</param>
    /// <exception cref="FormatException">
    /// A token does not match.
    /// </exception>
    public void Expect(params string[] words)
    {
        foreach (string word in words)
        {
            if (!Accept(word))
            {
                throw Error(AtEnd ? $"Expected '{word}' but the statement ended." : $"Expected '{word}' but found '{Peek()}'.");
            }
        }
    }

    /// <summary>
    /// Reads a name that may be qualified, such as <c>schema.table.column</c>.
    /// </summary>
    /// <remarks>
    /// Parts may be bare, [bracketed] or "quoted", in any mix: <c>[dbo].t</c> and <c>dbo."t"</c> both
    /// give <c>dbo</c> and <c>t</c>. Delimiters are removed.
    /// </remarks>
    /// <returns>
    /// The parts, outermost first.
    /// </returns>
    /// <exception cref="FormatException">
    /// The next token is not a name.
    /// </exception>
    public List<string> ReadNameParts()
    {
        var parts = new List<string>();
        do
        {
            string token = Peek();
            if (token.Length == 0 || token is "(" or ")" or "," or ";" or "::" || token[0] is '\'' or '=' or '<' or '>' or '!' or '+' or '-' or '*' or '/' or '%' or '|')
            {
                throw Error(AtEnd ? "Expected a name but the statement ended." : $"Expected a name but found '{token}'.");
            }

            position++;
            if (token[0] is '[' or '"')
            {
                parts.Add(Unquote(token));
            }
            else
            {
                parts.AddRange(token.Split('.'));
            }
        } while (parts[^1].Length == 0 || Peek().StartsWith('.'));
        parts.RemoveAll(part => part.Length == 0);
        return parts;
    }

    /// <summary>
    /// Reads a name and drops any schema or database prefix.
    /// </summary>
    /// <returns>
    /// The last part of the name.
    /// </returns>
    /// <exception cref="FormatException">
    /// The next token is not a name.
    /// </exception>
    public string ReadName() => ReadNameParts()[^1];

    /// <summary>
    /// Reads an optional parenthesised, comma-separated argument list such as <c>(10, 2)</c>.
    /// </summary>
    /// <remarks>
    /// A sign joins the token after it, so <c>(1, -1)</c> gives <c>1</c> and <c>-1</c>.
    /// </remarks>
    /// <returns>
    /// The arguments as written, or an empty list when the next token is not '('.
    /// </returns>
    /// <exception cref="FormatException">
    /// The list is not closed.
    /// </exception>
    public List<string> ReadArgs()
    {
        var args = new List<string>();
        if (!Accept("("))
        {
            return args;
        }

        for (string token; (token = Next()) != ")";)
        {
            if (token is "-" or "+")
            {
                args.Add(token == "-" ? "-" + Next() : Next());
            }
            else if (token != ",")
            {
                args.Add(token);
            }
        }

        return args;
    }

    /// <summary>
    /// Reads a parenthesised group, nested parentheses included, such as a CHECK expression, and
    /// discards it.
    /// </summary>
    /// <exception cref="FormatException">
    /// The next token is not '(' or the group is not closed.
    /// </exception>
    public void SkipGroup()
    {
        Expect("(");
        for (int depth = 1; depth > 0;)
        {
            depth += Next() switch { "(" => 1, ")" => -1, _ => 0 };
        }
    }

    /// <summary>
    /// Reads a parenthesised list of names, each optionally followed by ASC or DESC, which are dropped.
    /// </summary>
    /// <returns>
    /// The names, in order.
    /// </returns>
    /// <exception cref="FormatException">
    /// The next token is not '(' or the list is malformed.
    /// </exception>
    public string[] ReadNameList()
    {
        Expect("(");
        var names = new List<string>();
        do
        {
            names.Add(ReadName());
            if (!Accept("ASC"))
            {
                Accept("DESC");
            }
        } while (Accept(","));
        Expect(")");
        return names.ToArray();
    }

    /// <summary>
    /// Reads an optional alias: AS name, AS 'name', or a bare name that is not a keyword.
    /// </summary>
    /// <returns>
    /// The alias, or null when there is none.
    /// </returns>
    /// <exception cref="FormatException">
    /// AS is not followed by a name.
    /// </exception>
    public string? ReadAlias()
    {
        if (Accept("AS"))
        {
            return Peek().StartsWith('\'') ? Unquote(Next()) : ReadName();
        }

        string token = Peek();
        bool name = token.Length > 0 && (token[0] is '[' or '"' || ((char.IsLetter(token[0]) || token[0] == '_') && !token.Contains('.')));
        return name && !Keywords.Contains(token) ? ReadName() : null;
    }

    /// <summary>
    /// Parses an integer argument, such as a length or an identity seed, already read.
    /// </summary>
    /// <param name="text">The argument.</param>
    /// <returns>
    /// The value.
    /// </returns>
    /// <exception cref="FormatException">
    /// <paramref name="text"/> is not an integer.
    /// </exception>
    public long ReadInteger(string text) =>
        long.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long value)
            ? value
            : throw Error($"Expected an integer but found '{text}'.");

    /// <summary>
    /// Makes a syntax error that names the current line.
    /// </summary>
    /// <param name="message">What is wrong.</param>
    /// <returns>
    /// The exception, for the caller to throw.
    /// </returns>
    public FormatException Error(string message) => new($"Line {Line}: {message}");

    /// <summary>
    /// Tells whether a token is a [bracketed] or "quoted" name or a 'text' literal.
    /// </summary>
    /// <param name="token">The token.</param>
    /// <returns>
    /// True when the token starts with a delimiter.
    /// </returns>
    public static bool IsQuoted(string token) => token.Length > 0 && token[0] is '[' or '"' or '\'';

    /// <summary>
    /// Removes [ ], " " or ' ' delimiters and undoes doubled-delimiter escapes.
    /// </summary>
    /// <param name="token">The token.</param>
    /// <returns>
    /// The inner text, or the token unchanged when it is not delimited.
    /// </returns>
    public static string Unquote(string token) => token.Length == 0 ? token : token[0] switch
    {
        '[' => token[1..^1].Replace("]]", "]"),
        '"' => token[1..^1].Replace("\"\"", "\""),
        '\'' => token[1..^1].Replace("''", "'"),
        _ => token,
    };
}
