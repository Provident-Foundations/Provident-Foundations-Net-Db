using Provident.Foundations.NetDb.Syntax.Statements;

namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// Parses SQL scripts into ordered lists of statement syntax trees.
/// </summary>
/// <remarks>
/// This is the script-level entry point for turning text such as
/// <c>SELECT 1; SELECT 2</c> into statements. It delegates to the query and schema
/// parsers without executing the resulting nodes.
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
            if (sql.Accept(SyntaxConstants.Tokens.Semicolon) || sql.Accept(SyntaxConstants.Keywords.Go))
            {
                continue;
            }

            int line = sql.Line;
            if (sql.Accept(SyntaxConstants.Keywords.Set))
            {
                SkipSet(sql);
            }
            else
            {
                script.Add(
                    sql.Accept(SyntaxConstants.Keywords.Select) ? QueryParser.ParseSelect(sql, line)
                    : sql.Accept(SyntaxConstants.Keywords.Insert) ? QueryParser.ParseInsert(sql, line)
                    : sql.Accept(SyntaxConstants.Keywords.Update) ? QueryParser.ParseUpdate(sql, line)
                    : sql.Accept(SyntaxConstants.Keywords.Delete) ? QueryParser.ParseDelete(sql, line)
                    : sql.Accept(SyntaxConstants.Keywords.Truncate) ? QueryParser.ParseTruncate(sql, line)
                    : sql.Accept(SyntaxConstants.Keywords.Create, SyntaxConstants.Keywords.Table) ? DefinitionParser.ParseCreateTable(sql, line)
                    : sql.Accept(SyntaxConstants.Keywords.Create) ? DefinitionParser.ParseCreateIndex(sql, line)
                    : sql.Accept(SyntaxConstants.Keywords.Drop, SyntaxConstants.Keywords.Table) ? DefinitionParser.ParseDropTable(sql, line)
                    : sql.Accept(SyntaxConstants.Keywords.Drop, SyntaxConstants.Keywords.Index) ? DefinitionParser.ParseDropIndex(sql, line)
                    : sql.Accept(SyntaxConstants.Keywords.Alter, SyntaxConstants.Keywords.Table) ? DefinitionParser.ParseAlterTable(sql, line)
                    : sql.Accept(SyntaxConstants.Keywords.Comment, SyntaxConstants.Keywords.On) ? DefinitionParser.ParseComment(sql, line)
                    : sql.Accept(SyntaxConstants.Keywords.Fetch) ? DefinitionParser.ParseFetch(sql, line)
                    : throw sql.Error(string.Format(SyntaxConstants.Diagnostics.UnsupportedStatementStartingWith0, sql.Peek())));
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
        while (!sql.AtEnd && !sql.PeekIs(SyntaxConstants.Tokens.Semicolon))
        {
            if (sql.Accept(SyntaxConstants.Keywords.On) || sql.Accept(SyntaxConstants.Keywords.Off))
            {
                return;
            }

            if (sql.Accept(SyntaxConstants.Tokens.EqualSign) || sql.Accept(SyntaxConstants.Keywords.To))
            {
                do
                {
                    sql.Next();
                }
                while (sql.Accept(SyntaxConstants.Tokens.Comma));
                return;
            }
            sql.Next();
        }
    }
}
