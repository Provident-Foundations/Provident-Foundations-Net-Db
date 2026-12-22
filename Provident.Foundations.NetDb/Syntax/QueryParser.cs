using Provident.Foundations.NetDb.Syntax.Expressions;
using Provident.Foundations.NetDb.Syntax.Statements;
using System.Collections.Immutable;

namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// Parses the statements that read and change rows: SELECT, INSERT, UPDATE, DELETE and TRUNCATE.
/// </summary>
/// <remarks>
/// The script parser delegates row-reading and row-changing statements to this class,
/// which consumes tokens and builds statement nodes without executing them. For example,
/// it records the projection and source in <c>SELECT id FROM t</c>.
/// Each method starts just after the statement's first word; the grammar of each is at its node type.
/// </remarks>
internal static class QueryParser
{
    /// <summary>
    /// Words that end a select list where no comma follows.
    /// </summary>
    private static readonly ImmutableHashSet<string> ListEnd = ImmutableHashSet.Create(StringComparer.OrdinalIgnoreCase,
        SyntaxConstants.Keywords.From, SyntaxConstants.Keywords.Where, SyntaxConstants.Keywords.Group, SyntaxConstants.Keywords.Having,
        SyntaxConstants.Keywords.Order, SyntaxConstants.Keywords.Limit, SyntaxConstants.Keywords.Offset, SyntaxConstants.Keywords.Fetch,
        SyntaxConstants.Keywords.Union, SyntaxConstants.Keywords.Except, SyntaxConstants.Keywords.Intersect, SyntaxConstants.Keywords.Into,
        SyntaxConstants.Keywords.Returning, SyntaxConstants.Keywords.Select, SyntaxConstants.Keywords.Insert, SyntaxConstants.Keywords.Update,
        SyntaxConstants.Keywords.Delete, SyntaxConstants.Keywords.Truncate, SyntaxConstants.Keywords.Create, SyntaxConstants.Keywords.Alter,
        SyntaxConstants.Keywords.Drop, SyntaxConstants.Keywords.Comment, SyntaxConstants.Keywords.Set, SyntaxConstants.Keywords.Go);

    /// <summary>
    /// The words that begin a join kind which is not supported yet.
    /// </summary>
    private static readonly string[] UnsupportedJoinWords = [SyntaxConstants.Keywords.Right, SyntaxConstants.Keywords.Full, SyntaxConstants.Keywords.Cross];

    /// <summary>
    /// Parses a SELECT.
    /// </summary>
    /// <param name="sql">The script, positioned after SELECT.</param>
    /// <param name="line">The line on which SELECT is written.</param>
    /// <returns>
    /// The statement.
    /// </returns>
    /// <exception cref="FormatException">
    /// The statement is malformed, joins tables, or limits its rows twice.
    /// </exception>
    public static SelectStatement ParseSelect(SqlTokenReader sql, int line)
    {
        bool distinct = sql.Accept(SyntaxConstants.Keywords.Distinct);
        if (!distinct)
        {
            sql.Accept(SyntaxConstants.Keywords.All);
        }

        SqlExpression? limit = sql.Accept(SyntaxConstants.Keywords.Top) ? ExpressionParser.ParseTerm(sql) : null;
        List<SelectItem> items = ParseList(sql);
        if (!sql.AtEnd && !(sql.Peek() is SyntaxConstants.Tokens.CloseParenthesis or SyntaxConstants.Tokens.Semicolon || ListEnd.Contains(sql.Peek())))
        {
            throw sql.Error(string.Format(SyntaxConstants.Diagnostics.ExpectedOrFromButFound0, sql.Peek()));
        }

        string? table = null, alias = null;
        SelectStatement? subquery = null;
        List<JoinClause> joins = new List<JoinClause>();
        if (sql.Accept(SyntaxConstants.Keywords.From))
        {
            (table, subquery) = ParseSource(sql);
            alias = sql.ReadAlias();
            if (sql.Accept(SyntaxConstants.Keywords.With))
            {
                sql.SkipGroup();
            }

            while (ParseJoin(sql) is { } join)
            {
                joins.Add(join);
            }
        }

        SqlExpression? where = sql.Accept(SyntaxConstants.Keywords.Where) ? ExpressionParser.Parse(sql) : null;
        List<SqlExpression> groupBy = new List<SqlExpression>();
        if (sql.Accept(SyntaxConstants.Keywords.Group, SyntaxConstants.Keywords.By))
        {
            do
            {
                groupBy.Add(ExpressionParser.Parse(sql));
            }
            while (sql.Accept(SyntaxConstants.Tokens.Comma));
        }

        SqlExpression? having = sql.Accept(SyntaxConstants.Keywords.Having) ? ExpressionParser.Parse(sql, aggregates: true) : null;
        List<OrderItem> order = new List<OrderItem>();
        if (sql.Accept(SyntaxConstants.Keywords.Order, SyntaxConstants.Keywords.By))
        {
            do
            {
                SqlExpression value = ExpressionParser.Parse(sql, aggregates: true);
                bool descending = sql.Accept(SyntaxConstants.Keywords.Desc);
                if (!descending)
                {
                    sql.Accept(SyntaxConstants.Keywords.Asc);
                }

                bool nullsFirst = sql.Accept(SyntaxConstants.Keywords.Nulls, SyntaxConstants.Keywords.First) || (!sql.Accept(SyntaxConstants.Keywords.Nulls, SyntaxConstants.Keywords.Last) && !descending);
                order.Add(new OrderItem(value, descending, nullsFirst));
            } while (sql.Accept(SyntaxConstants.Tokens.Comma));
        }

        SqlExpression? offset = null;
        if (sql.Accept(SyntaxConstants.Keywords.Limit))
        {
            limit = limit is null ? ExpressionParser.ParseTerm(sql) : throw sql.Error(SyntaxConstants.Diagnostics.UseTopOrLimitNotBoth);
            if (sql.Accept(SyntaxConstants.Keywords.Offset))
            {
                offset = ExpressionParser.ParseTerm(sql);
            }
        }
        else
        {
            if (sql.Accept(SyntaxConstants.Keywords.Offset))
            {
                offset = ExpressionParser.ParseTerm(sql);
                if (!sql.Accept(SyntaxConstants.Keywords.Rows))
                {
                    sql.Accept(SyntaxConstants.Keywords.Row);
                }
            }

            // Entity Framework writes FETCH FIRST n ROWS ONLY without OFFSET for Take, First and Single.
            if (sql.Accept(SyntaxConstants.Keywords.Fetch))
            {
                if (!sql.Accept(SyntaxConstants.Keywords.Next))
                {
                    sql.Expect(SyntaxConstants.Keywords.First);
                }

                SqlExpression count = sql.PeekIs(SyntaxConstants.Keywords.Row) || sql.PeekIs(SyntaxConstants.Keywords.Rows) ? new Literal(sql.Line, 1) : ExpressionParser.ParseTerm(sql);
                limit = limit is null ? count : throw sql.Error(SyntaxConstants.Diagnostics.UseTopOrFetchNotBoth);
                if (!sql.Accept(SyntaxConstants.Keywords.Rows))
                {
                    sql.Expect(SyntaxConstants.Keywords.Row);
                }

                sql.Expect(SyntaxConstants.Keywords.Only);
            }
        }

        return new SelectStatement(line)
        {
            Distinct = distinct,
            Items = items,
            Table = table,
            Subquery = subquery,
            Alias = alias,
            Joins = joins,
            Where = where,
            GroupBy = groupBy,
            Having = having,
            OrderBy = order,
            Limit = limit,
            Offset = offset,
        };
    }

    /// <summary>
    /// Parses one join of a FROM clause, if the next words begin one.
    /// </summary>
    /// <param name="sql">The script, positioned after the last table named.</param>
    /// <returns>
    /// The join, or null when the next words do not begin one.
    /// </returns>
    /// <exception cref="FormatException">
    /// The join is malformed or is of a kind that is not supported.
    /// </exception>
    private static JoinClause? ParseJoin(SqlTokenReader sql)
    {
        JoinKind kind;
        if (sql.Accept(SyntaxConstants.Keywords.Inner))
        {
            sql.Expect(SyntaxConstants.Keywords.Join);
            kind = JoinKind.Inner;
        }
        else if (sql.Accept(SyntaxConstants.Keywords.Join))
        {
            kind = JoinKind.Inner;
        }
        else if (sql.Accept(SyntaxConstants.Keywords.Left))
        {
            sql.Accept(SyntaxConstants.Keywords.Outer);
            sql.Expect(SyntaxConstants.Keywords.Join);
            kind = JoinKind.Left;
        }
        else if (sql.PeekIs(SyntaxConstants.Tokens.Comma))
        {
            throw sql.Error(SyntaxConstants.Diagnostics.TablesCannotBeListedWithCommasUseJoinOnInstead);
        }
        else if (UnsupportedJoinWords.Any(word => sql.PeekIs(word)))
        {
            throw sql.Error(SyntaxConstants.Diagnostics.RightFullAndCrossJoinsAreNotSupportedYetUseInnerJoinOrLeftJoin);
        }
        else
        {
            return null;
        }

        (string? table, SelectStatement? subquery) = ParseSource(sql);
        string? alias = sql.ReadAlias();
        sql.Expect(SyntaxConstants.Keywords.On);
        return new JoinClause(kind, table, subquery, alias, ExpressionParser.Parse(sql));
    }

    /// <summary>
    /// Parses what a FROM or JOIN reads rows from: a table name, or a parenthesised SELECT.
    /// </summary>
    /// <param name="sql">The script, positioned at the table name or '('.</param>
    /// <returns>
    /// The table's name, or the subquery, with the other null.
    /// </returns>
    /// <exception cref="FormatException">
    /// The next words are neither a name nor a complete subquery.
    /// </exception>
    private static (string? Table, SelectStatement? Subquery) ParseSource(SqlTokenReader sql)
    {
        if (!sql.Accept(SyntaxConstants.Tokens.OpenParenthesis))
        {
            return (sql.ReadName(), null);
        }

        int at = sql.Line;
        sql.Expect(SyntaxConstants.Keywords.Select);
        SelectStatement subquery = ParseSelect(sql, at);
        sql.Expect(SyntaxConstants.Tokens.CloseParenthesis);
        return (null, subquery);
    }

    /// <summary>
    /// Parses an INSERT.
    /// </summary>
    /// <param name="sql">The script, positioned after INSERT.</param>
    /// <param name="line">The line on which INSERT is written.</param>
    /// <returns>
    /// The statement.
    /// </returns>
    /// <exception cref="FormatException">
    /// The statement is malformed.
    /// </exception>
    public static InsertStatement ParseInsert(SqlTokenReader sql, int line)
    {
        sql.Accept(SyntaxConstants.Keywords.Into);
        string table = sql.ReadName();
        string[]? columns = sql.PeekIs(SyntaxConstants.Tokens.OpenParenthesis) && !sql.PeekIs(SyntaxConstants.Keywords.Select, 1) ? sql.ReadNameList() : null;
        List<SelectItem>? output = sql.Accept(SyntaxConstants.Keywords.Output) ? ParseList(sql) : null;

        List<IReadOnlyList<SqlExpression?>> rows = new List<IReadOnlyList<SqlExpression?>>();
        SelectStatement? select = null;
        if (sql.Accept(SyntaxConstants.Keywords.Default, SyntaxConstants.Keywords.Values))
        {
            rows.Add([]);
        }
        else if (sql.Accept(SyntaxConstants.Keywords.Values))
        {
            do
            {
                sql.Expect(SyntaxConstants.Tokens.OpenParenthesis);
                List<SqlExpression?> values = new List<SqlExpression?>();
                do
                {
                    values.Add(sql.Accept(SyntaxConstants.Keywords.Default) ? null : ExpressionParser.Parse(sql));
                }
                while (sql.Accept(SyntaxConstants.Tokens.Comma));
                sql.Expect(SyntaxConstants.Tokens.CloseParenthesis);
                rows.Add(values);
            } while (sql.Accept(SyntaxConstants.Tokens.Comma));
        }
        else
        {
            bool nested = sql.Accept(SyntaxConstants.Tokens.OpenParenthesis);
            int at = sql.Line;
            sql.Expect(SyntaxConstants.Keywords.Select);
            select = ParseSelect(sql, at);
            if (nested)
            {
                sql.Expect(SyntaxConstants.Tokens.CloseParenthesis);
            }
        }

        return new InsertStatement(line, table) { Columns = columns, Rows = rows, Select = select, Output = ParseReturning(sql, output) };
    }

    /// <summary>
    /// Parses an UPDATE.
    /// </summary>
    /// <param name="sql">The script, positioned after UPDATE.</param>
    /// <param name="line">The line on which UPDATE is written.</param>
    /// <returns>
    /// The statement.
    /// </returns>
    /// <exception cref="FormatException">
    /// The statement is malformed, or has FROM.
    /// </exception>
    public static UpdateStatement ParseUpdate(SqlTokenReader sql, int line)
    {
        string table = sql.ReadName();
        string? alias = sql.ReadAlias();
        sql.Expect(SyntaxConstants.Keywords.Set);
        List<Assignment> sets = new List<Assignment>();
        do
        {
            string column = sql.ReadName();
            sql.Expect(SyntaxConstants.Tokens.EqualSign);
            sets.Add(new Assignment(column, sql.Accept(SyntaxConstants.Keywords.Default) ? null : ExpressionParser.Parse(sql)));
        } while (sql.Accept(SyntaxConstants.Tokens.Comma));
        List<SelectItem>? output = sql.Accept(SyntaxConstants.Keywords.Output) ? ParseList(sql) : null;
        if (sql.PeekIs(SyntaxConstants.Keywords.From))
        {
            throw sql.Error(SyntaxConstants.Diagnostics.UpdateFromIsNotSupportedYet);
        }

        SqlExpression? where = sql.Accept(SyntaxConstants.Keywords.Where) ? ExpressionParser.Parse(sql) : null;
        return new UpdateStatement(line, table) { Alias = alias, Sets = sets, Where = where, Output = ParseReturning(sql, output) };
    }

    /// <summary>
    /// Parses a DELETE.
    /// </summary>
    /// <param name="sql">The script, positioned after DELETE.</param>
    /// <param name="line">The line on which DELETE is written.</param>
    /// <returns>
    /// The statement.
    /// </returns>
    /// <exception cref="FormatException">
    /// The statement is malformed.
    /// </exception>
    public static DeleteStatement ParseDelete(SqlTokenReader sql, int line)
    {
        sql.Accept(SyntaxConstants.Keywords.From);
        string table = sql.ReadName();
        string? alias = sql.ReadAlias();
        List<SelectItem>? output = sql.Accept(SyntaxConstants.Keywords.Output) ? ParseList(sql) : null;
        SqlExpression? where = sql.Accept(SyntaxConstants.Keywords.Where) ? ExpressionParser.Parse(sql) : null;
        return new DeleteStatement(line, table) { Alias = alias, Where = where, Output = ParseReturning(sql, output) };
    }

    /// <summary>
    /// Parses a TRUNCATE.
    /// </summary>
    /// <param name="sql">The script, positioned after TRUNCATE.</param>
    /// <param name="line">The line on which TRUNCATE is written.</param>
    /// <returns>
    /// The equivalent DELETE.
    /// </returns>
    /// <exception cref="FormatException">
    /// The table's name is missing.
    /// </exception>
    public static DeleteStatement ParseTruncate(SqlTokenReader sql, int line)
    {
        sql.Accept(SyntaxConstants.Keywords.Table);
        return new DeleteStatement(line, sql.ReadName());
    }

    /// <summary>
    /// Parses a select list, or the list of an OUTPUT or RETURNING clause.
    /// </summary>
    /// <param name="sql">The script, positioned at the list.</param>
    /// <returns>
    /// The items.
    /// </returns>
    /// <exception cref="FormatException">
    /// An item is malformed.
    /// </exception>
    private static List<SelectItem> ParseList(SqlTokenReader sql)
    {
        List<SelectItem> items = new List<SelectItem>();
        do
        {
            int line = sql.Line;
            string token = sql.Peek();
            if (sql.Accept(SyntaxConstants.Tokens.Star))
            {
                items.Add(new SelectItem(new ColumnReference(line, null, SyntaxConstants.Tokens.Star), null));
            }
            else if (sql.PeekIs(SyntaxConstants.Tokens.Star, 1) && token.Length > 1 && token[^1] == '.' && !char.IsAsciiDigit(token[0]) && !SqlTokenReader.IsQuoted(token))
            {
                sql.Next();
                sql.Next();
                items.Add(new SelectItem(new ColumnReference(line, token[..^1].Split('.')[^1], SyntaxConstants.Tokens.Star), null));
            }
            else if (sql.PeekIs(SyntaxConstants.Tokens.Dot, 1) && sql.PeekIs(SyntaxConstants.Tokens.Star, 2))
            {
                sql.Next();
                sql.Next();
                sql.Next();
                items.Add(new SelectItem(new ColumnReference(line, SqlTokenReader.Unquote(token), SyntaxConstants.Tokens.Star), null));
            }
            else
            {
                SqlExpression value = ExpressionParser.Parse(sql, aggregates: true);
                items.Add(new SelectItem(value, sql.ReadAlias()));
            }
        } while (sql.Accept(SyntaxConstants.Tokens.Comma));
        return items;
    }

    /// <summary>
    /// Parses an optional RETURNING clause.
    /// </summary>
    /// <param name="sql">The script.</param>
    /// <param name="output">The statement's OUTPUT list, if it had one.</param>
    /// <returns>
    /// The RETURNING list, or <paramref name="output"/> when there is none.
    /// </returns>
    /// <exception cref="FormatException">
    /// The statement has both.
    /// </exception>
    private static List<SelectItem>? ParseReturning(SqlTokenReader sql, List<SelectItem>? output) =>
        !sql.Accept(SyntaxConstants.Keywords.Returning) ? output
        : output is null ? ParseList(sql)
        : throw sql.Error(SyntaxConstants.Diagnostics.UseOutputOrReturningNotBoth);
}
