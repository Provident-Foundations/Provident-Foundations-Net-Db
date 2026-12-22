using Provident.Foundations.Constants;
using System.Globalization;

namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// Splits SQL text into tokens and hands them out in order, with the small reading helpers that
/// every parser shares: names, name lists, aliases and argument lists.
/// </summary>
/// <remarks>
/// Statement, expression, and type parsers use this reader to inspect and consume tokens,
/// for example while parsing <c>SELECT id FROM t</c>. It tracks the current position and
/// source lines so parsers can report errors at the point where reading stopped.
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
    #region Keyword Definitions List
    /// <summary>
    /// Words that end an expression or a clause, so they are never taken as bare names or aliases.
    /// </summary>
    public static readonly HashSet<string> Keywords = new(StringComparer.OrdinalIgnoreCase)
    {
        SyntaxConstants.Keywords.All, SyntaxConstants.Keywords.And, SyntaxConstants.Keywords.As, SyntaxConstants.Keywords.Asc,
        SyntaxConstants.Keywords.Between, SyntaxConstants.Keywords.By, SyntaxConstants.Keywords.Cross, SyntaxConstants.Keywords.Default,
        SyntaxConstants.Keywords.Desc, SyntaxConstants.Keywords.Distinct, SyntaxConstants.Keywords.Else, SyntaxConstants.Keywords.End,
        SyntaxConstants.Keywords.Escape, SyntaxConstants.Keywords.Except, SyntaxConstants.Keywords.Fetch, SyntaxConstants.Keywords.From,
        SyntaxConstants.Keywords.Full, SyntaxConstants.Keywords.Group, SyntaxConstants.Keywords.Having, SyntaxConstants.Keywords.Ilike,
        SyntaxConstants.Keywords.In, SyntaxConstants.Keywords.Inner, SyntaxConstants.Keywords.Intersect, SyntaxConstants.Keywords.Into,
        SyntaxConstants.Keywords.Is, SyntaxConstants.Keywords.Join, SyntaxConstants.Keywords.Left, SyntaxConstants.Keywords.Like,
        SyntaxConstants.Keywords.Limit, SyntaxConstants.Keywords.Not, SyntaxConstants.Keywords.Nulls, SyntaxConstants.Keywords.Offset,
        SyntaxConstants.Keywords.On, SyntaxConstants.Keywords.Or, SyntaxConstants.Keywords.Order, SyntaxConstants.Keywords.Outer,
        SyntaxConstants.Keywords.Output, SyntaxConstants.Keywords.Returning, SyntaxConstants.Keywords.Right, SyntaxConstants.Keywords.Rows,
        SyntaxConstants.Keywords.Set, SyntaxConstants.Keywords.Then, SyntaxConstants.Keywords.Union, SyntaxConstants.Keywords.Using,
        SyntaxConstants.Keywords.Values, SyntaxConstants.Keywords.When, SyntaxConstants.Keywords.Where, SyntaxConstants.Keywords.With,
        SyntaxConstants.Keywords.Alter, SyntaxConstants.Keywords.Comment, SyntaxConstants.Keywords.Create, SyntaxConstants.Keywords.Delete,
        SyntaxConstants.Keywords.Drop, SyntaxConstants.Keywords.Go, SyntaxConstants.Keywords.Insert, SyntaxConstants.Keywords.Select,
        SyntaxConstants.Keywords.Truncate, SyntaxConstants.Keywords.Update,
    };
    #endregion

    #region Private Member Declarations
    /// <summary>
    /// The list of tokens in the statement.
    /// </summary>
    private readonly List<string> _tokens = [];
    /// <summary>
    /// The list of lines in the statement.
    /// </summary>
    private readonly List<int> _lines = [];
    /// <summary>
    /// The current position index.
    /// </summary>
    private int _position;
    #endregion

    #region Constructor(s)
    /// <summary>
    /// Iniializes a new instanc of the <see cref="SqlTokenReader"/> class. 
    /// </summary>
    /// <param name="sql">
    /// The SQL text: any number of statements to be tokenized.
    /// </param>
    /// <exception cref="FormatException">
    /// A quoted run or block comment is not closed.
    /// </exception>
    public SqlTokenReader(string sql)
    {
        List<SqlSyntaxToken> tokenList = SqlSyntax.Scan(sql, true);
        
        // Iterate over each raw SQL token, skipping whitespace and comments, and add the rest to the token list.
        foreach (SqlSyntaxToken token in tokenList)
        {
            if (token.Kind is SqlSyntaxKind.Whitespace or SqlSyntaxKind.Comment)
            {
                continue;
            }
            _tokens.Add(sql.Substring(token.Start, token.Length));
            _lines.Add(token.Line);
        }
    }
    #endregion

    #region Public Properties
    /// <summary>
    /// Gets a value indicating whether all tokens have been read.
    /// </summary>
    /// <value>
    /// <b>true</b> when every token has been read; otherwise, <b>false</b>.
    /// </value>
    public bool AtEnd => _position >= _tokens.Count;

    /// <summary>
    /// Gets or sets the index of the next token. Setting it goes back, or forward, to a point already found.
    /// </summary>
    /// <value>
    /// An integer indicating the index of the next token being used.
    /// </value>
    public int Position
    {
        get => _position;
        set => _position = value;
    }


    /// <summary>
    /// Gets the line of the next token, or of the last token once all have been read.
    /// </summary>
    public int Line
    {
        // Return a 1 if the list of lines is zero; otherwise, return the line of the next token, or the last token if all have been read.
        get => _lines.Count == 0 ? 1 : _lines[System.Math.Min(_position, _lines.Count - 1)];
    }

    /// <summary>
    /// Returns a token without reading it.
    /// </summary>
    /// <param name="ahead">How far past the next token to look; 0 is the next token.</param>
    /// <returns>
    /// The token, or an empty string past the end.
    /// </returns>
    public string Peek(int ahead = 0) => _position + ahead < _tokens.Count ? _tokens[_position + ahead] : SyntaxConstants.Tokens.Empty;

    /// <summary>
    /// Tells whether a token is <paramref name="word"/>, ignoring case, without reading it.
    /// </summary>
    /// <param name="word">The keyword or punctuation.</param>
    /// <param name="ahead">How far past the next token to look; 0 is the next token.</param>
    /// <returns>
    /// True when the token matches.
    /// </returns>
    public bool PeekIs(string word, int ahead = 0) => Peek(ahead).Equals(word, StringComparison.OrdinalIgnoreCase);
    #endregion

    #region Public Methods / Functions
    /// <summary>
    /// Reads the next token.
    /// </summary>
    /// <returns>
    /// The token.
    /// </returns>
    /// <exception cref="FormatException">
    /// Every token has been read.
    /// </exception>
    public string Next() => _position < _tokens.Count ? _tokens[_position++] : throw Error(SyntaxConstants.Diagnostics.UnexpectedEndOfStatement);

    /// <summary>
    /// Reads the parameter list of <paramref name="words"/> if the next tokens are exactly those, ignoring case.
    /// </summary>
    /// <param name="words">
    /// An array of <see cref="string"/> containing the keywords, in order.
    /// </param>
    /// <returns>
    /// <b>true</b> if all of the tokens are read, when they all match; otherwise false, with none read.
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

        _position += words.Length;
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
                throw Error(AtEnd ? string.Format(SyntaxConstants.Diagnostics.Expected0ButTheStatementEnded, word) : string.Format(SyntaxConstants.Diagnostics.Expected0ButFound1, word, Peek()));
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
        List<string> parts = new List<string>();
        do
        {
            string token = Peek();
            if (token.Length == 0 || token is SyntaxConstants.Tokens.OpenParenthesis or SyntaxConstants.Tokens.CloseParenthesis or SyntaxConstants.Tokens.Comma or SyntaxConstants.Tokens.Semicolon or SyntaxConstants.Tokens.DoubleColon || token[0] is '\'' or '=' or '<' or '>' or '!' or '+' or '-' or '*' or '/' or '%' or '|')
            {
                throw Error(AtEnd ? SyntaxConstants.Diagnostics.ExpectedANameButTheStatementEnded : string.Format(SyntaxConstants.Diagnostics.ExpectedANameButFound0, token));
            }

            _position++;
            if (token[0] is '[' or '"')
            {
                parts.Add(Unquote(token));
            }
            else
            {
                parts.AddRange(token.Split('.'));
            }
        } while (parts[^1].Length == 0 || Peek().StartsWith('.'));

        // Remove the empty entries.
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
        List<string> args = new List<string>();
        if (!Accept(SyntaxConstants.Tokens.OpenParenthesis))
        {
            return args;
        }

        for (string token; (token = Next()) != SyntaxConstants.Tokens.CloseParenthesis;)
        {
            if (token is SyntaxConstants.Tokens.Minus or SyntaxConstants.Tokens.Plus)
            {
                args.Add(token == SyntaxConstants.Tokens.Minus ? SyntaxConstants.Tokens.Minus + Next() : Next());
            }
            else if (token != SyntaxConstants.Tokens.Comma)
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
        Expect(SyntaxConstants.Tokens.OpenParenthesis);
        for (int depth = 1; depth > 0;)
        {
            depth += Next() switch
            {
                SyntaxConstants.Tokens.OpenParenthesis => 1,
                SyntaxConstants.Tokens.CloseParenthesis => -1,
                _ => 0
            };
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
        Expect(SyntaxConstants.Tokens.OpenParenthesis);
        List<string> names = new List<string>();
        do
        {
            names.Add(ReadName());
            if (!Accept(SyntaxConstants.Keywords.Asc))
            {
                Accept(SyntaxConstants.Keywords.Desc);
            }
        } while (Accept(SyntaxConstants.Tokens.Comma));
        Expect(SyntaxConstants.Tokens.CloseParenthesis);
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
        if (Accept(SyntaxConstants.Keywords.As))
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
            : throw Error(string.Format(SyntaxConstants.Diagnostics.ExpectedAnIntegerButFound0, text));

    /// <summary>
    /// Makes a syntax error that names the current line.
    /// </summary>
    /// <param name="message">What is wrong.</param>
    /// <returns>
    /// The exception, for the caller to throw.
    /// </returns>
    public FormatException Error(string message) => new(string.Format(SyntaxConstants.Diagnostics.Line01, Line, message));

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
        '[' => token[1..^1].Replace(SyntaxConstants.Tokens.EscapedCloseBracket, SyntaxConstants.Tokens.CloseBracket),
        '"' => token[1..^1].Replace(SyntaxConstants.Tokens.EscapedDoubleQuote, SyntaxConstants.Tokens.DoubleQuote),
        '\'' => token[1..^1].Replace(SyntaxConstants.Tokens.EscapedSingleQuote, SyntaxConstants.Tokens.SingleQuote),
        _ => token,
    };
    #endregion
}
