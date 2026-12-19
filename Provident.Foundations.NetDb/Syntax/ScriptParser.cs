namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// Parses scripts into lists of statements.
/// </summary>
/// <remarks>
/// <para>
/// Statements may be separated by semicolons, GO, or nothing. A script is parsed whole before any
/// of it runs, so a syntax error anywhere stops it before it changes anything.
/// </para>
/// <para>
/// SET statements (<c>SET NOCOUNT ON</c>, <c>SET IDENTITY_INSERT t ON</c>, <c>SET search_path = x</c>
/// and the like) change nothing here and leave no statement. Identity columns always accept values.
/// </para>
/// </remarks>
internal static class ScriptParser
{
    /// <summary>
    /// Parses every statement of a script.
    /// </summary>
    /// <param name="text">The script.</param>
    /// <returns>
    /// The statements, in order.
    /// </returns>
    /// <exception cref="FormatException">
    /// A statement is malformed or unsupported; the message starts with its line.
    /// </exception>
    public static List<SqlStatement> Parse(string text) => Parse(text, CancellationToken.None);

    /// <summary>
    /// Parses every statement of a script on a thread-pool thread.
    /// </summary>
    /// <param name="text">The script.</param>
    /// <param name="cancellationToken">Cancels the parse; it is checked before each statement.</param>
    /// <returns>
    /// The statements, in order.
    /// </returns>
    /// <exception cref="FormatException">
    /// A statement is malformed or unsupported; the message starts with its line.
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// The token was canceled.
    /// </exception>
    public static Task<List<SqlStatement>> ParseAsync(string text, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(text);
        return Task.Run(() => Parse(text, cancellationToken), cancellationToken);
    }

    internal static List<SqlStatement> Parse(string text, CancellationToken cancellationToken)
    {
        SqlTokenReader sql = new SqlTokenReader(text);
        List<SqlStatement> script = new List<SqlStatement>();
        while (!sql.AtEnd)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (sql.Accept(";") || sql.Accept("GO"))
            {
                continue;
            }

            int line = sql.Line;
            if (sql.Accept("SET"))
            {
                SkipSet(sql);
            }
            else
            {
                script.Add(
                    sql.Accept("SELECT") ? QueryParser.ParseSelect(sql, line)
                    : sql.Accept("INSERT") ? QueryParser.ParseInsert(sql, line)
                    : sql.Accept("UPDATE") ? QueryParser.ParseUpdate(sql, line)
                    : sql.Accept("DELETE") ? QueryParser.ParseDelete(sql, line)
                    : sql.Accept("TRUNCATE") ? QueryParser.ParseTruncate(sql, line)
                    : sql.Accept("CREATE", "TABLE") ? DefinitionParser.ParseCreateTable(sql, line)
                    : sql.Accept("CREATE") ? DefinitionParser.ParseCreateIndex(sql, line)
                    : sql.Accept("DROP", "TABLE") ? DefinitionParser.ParseDropTable(sql, line)
                    : sql.Accept("DROP", "INDEX") ? DefinitionParser.ParseDropIndex(sql, line)
                    : sql.Accept("ALTER", "TABLE") ? DefinitionParser.ParseAlterTable(sql, line)
                    : sql.Accept("COMMENT", "ON") ? DefinitionParser.ParseComment(sql, line)
                    : sql.Accept("FETCH") ? DefinitionParser.ParseFetch(sql, line)
                    : throw sql.Error($"Unsupported statement starting with '{sql.Peek()}'."));
            }
        }
        return script;
    }

    /// <summary>
    /// Reads a SET statement and drops it.
    /// </summary>
    /// <param name="sql">The script, positioned after SET.</param>
    private static void SkipSet(SqlTokenReader sql)
    {
        while (!sql.AtEnd && !sql.PeekIs(";"))
        {
            if (sql.Accept("ON") || sql.Accept("OFF"))
            {
                return;
            }

            if (sql.Accept("=") || sql.Accept("TO"))
            {
                do
                {
                    sql.Next();
                }
                while (sql.Accept(","));
                return;
            }
            sql.Next();
        }
    }
}
