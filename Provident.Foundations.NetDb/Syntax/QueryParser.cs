using System.Collections.Immutable;

namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// Parses the statements that read and change rows: SELECT, INSERT, UPDATE, DELETE and TRUNCATE.
/// </summary>
/// <remarks>
/// Each method starts just after the statement's first word; the grammar of each is at its node type.
/// </remarks>
internal static class QueryParser
{
    /// <summary>
    /// Words that end a select list where no comma follows.
    /// </summary>
    private static readonly ImmutableHashSet<string> ListEnd = ImmutableHashSet.Create(StringComparer.OrdinalIgnoreCase,
        "FROM", "WHERE", "GROUP", "HAVING", "ORDER", "LIMIT", "OFFSET", "FETCH", "UNION", "EXCEPT", "INTERSECT",
        "INTO", "RETURNING", "SELECT", "INSERT", "UPDATE", "DELETE", "TRUNCATE", "CREATE", "ALTER", "DROP",
        "COMMENT", "SET", "GO");

    /// <summary>
    /// The words that begin a join kind which is not supported yet.
    /// </summary>
    private static readonly string[] UnsupportedJoinWords = ["RIGHT", "FULL", "CROSS"];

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
        bool distinct = sql.Accept("DISTINCT");
        if (!distinct)
        {
            sql.Accept("ALL");
        }

        SqlExpression? limit = sql.Accept("TOP") ? ExpressionParser.ParseTerm(sql) : null;
        List<SelectItem> items = ParseList(sql);
        if (!sql.AtEnd && !(sql.Peek() is ")" or ";" || ListEnd.Contains(sql.Peek())))
        {
            throw sql.Error($"Expected ',' or FROM but found '{sql.Peek()}'.");
        }

        string? table = null, alias = null;
        SelectStatement? subquery = null;
        List<JoinClause> joins = new List<JoinClause>();
        if (sql.Accept("FROM"))
        {
            (table, subquery) = ParseSource(sql);
            alias = sql.ReadAlias();
            if (sql.Accept("WITH"))
            {
                sql.SkipGroup();
            }

            while (ParseJoin(sql) is { } join)
            {
                joins.Add(join);
            }
        }

        SqlExpression? where = sql.Accept("WHERE") ? ExpressionParser.Parse(sql) : null;
        List<SqlExpression> groupBy = new List<SqlExpression>();
        if (sql.Accept("GROUP", "BY"))
        {
            do
            {
                groupBy.Add(ExpressionParser.Parse(sql));
            }
            while (sql.Accept(","));
        }

        SqlExpression? having = sql.Accept("HAVING") ? ExpressionParser.Parse(sql, aggregates: true) : null;
        List<OrderItem> order = new List<OrderItem>();
        if (sql.Accept("ORDER", "BY"))
        {
            do
            {
                SqlExpression value = ExpressionParser.Parse(sql, aggregates: true);
                bool descending = sql.Accept("DESC");
                if (!descending)
                {
                    sql.Accept("ASC");
                }

                bool nullsFirst = sql.Accept("NULLS", "FIRST") || (!sql.Accept("NULLS", "LAST") && !descending);
                order.Add(new OrderItem(value, descending, nullsFirst));
            } while (sql.Accept(","));
        }

        SqlExpression? offset = null;
        if (sql.Accept("LIMIT"))
        {
            limit = limit is null ? ExpressionParser.ParseTerm(sql) : throw sql.Error("Use TOP or LIMIT, not both.");
            if (sql.Accept("OFFSET"))
            {
                offset = ExpressionParser.ParseTerm(sql);
            }
        }
        else
        {
            if (sql.Accept("OFFSET"))
            {
                offset = ExpressionParser.ParseTerm(sql);
                if (!sql.Accept("ROWS"))
                {
                    sql.Accept("ROW");
                }
            }

            // Entity Framework writes FETCH FIRST n ROWS ONLY without OFFSET for Take, First and Single.
            if (sql.Accept("FETCH"))
            {
                if (!sql.Accept("NEXT"))
                {
                    sql.Expect("FIRST");
                }

                SqlExpression count = sql.PeekIs("ROW") || sql.PeekIs("ROWS") ? new Literal(sql.Line, 1) : ExpressionParser.ParseTerm(sql);
                limit = limit is null ? count : throw sql.Error("Use TOP or FETCH, not both.");
                if (!sql.Accept("ROWS"))
                {
                    sql.Expect("ROW");
                }

                sql.Expect("ONLY");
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
        if (sql.Accept("INNER"))
        {
            sql.Expect("JOIN");
            kind = JoinKind.Inner;
        }
        else if (sql.Accept("JOIN"))
        {
            kind = JoinKind.Inner;
        }
        else if (sql.Accept("LEFT"))
        {
            sql.Accept("OUTER");
            sql.Expect("JOIN");
            kind = JoinKind.Left;
        }
        else if (sql.PeekIs(","))
        {
            throw sql.Error("Tables cannot be listed with commas; use JOIN ... ON instead.");
        }
        else if (UnsupportedJoinWords.Any(word => sql.PeekIs(word)))
        {
            throw sql.Error("RIGHT, FULL and CROSS joins are not supported yet; use INNER JOIN or LEFT JOIN.");
        }
        else
        {
            return null;
        }

        (string? table, SelectStatement? subquery) = ParseSource(sql);
        string? alias = sql.ReadAlias();
        sql.Expect("ON");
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
        if (!sql.Accept("("))
        {
            return (sql.ReadName(), null);
        }

        int at = sql.Line;
        sql.Expect("SELECT");
        SelectStatement subquery = ParseSelect(sql, at);
        sql.Expect(")");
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
        sql.Accept("INTO");
        string table = sql.ReadName();
        string[]? columns = sql.PeekIs("(") && !sql.PeekIs("SELECT", 1) ? sql.ReadNameList() : null;
        List<SelectItem>? output = sql.Accept("OUTPUT") ? ParseList(sql) : null;

        List<IReadOnlyList<SqlExpression?>> rows = new List<IReadOnlyList<SqlExpression?>>();
        SelectStatement? select = null;
        if (sql.Accept("DEFAULT", "VALUES"))
        {
            rows.Add([]);
        }
        else if (sql.Accept("VALUES"))
        {
            do
            {
                sql.Expect("(");
                List<SqlExpression?> values = new List<SqlExpression?>();
                do
                {
                    values.Add(sql.Accept("DEFAULT") ? null : ExpressionParser.Parse(sql));
                }
                while (sql.Accept(","));
                sql.Expect(")");
                rows.Add(values);
            } while (sql.Accept(","));
        }
        else
        {
            bool nested = sql.Accept("(");
            int at = sql.Line;
            sql.Expect("SELECT");
            select = ParseSelect(sql, at);
            if (nested)
            {
                sql.Expect(")");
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
        sql.Expect("SET");
        List<Assignment> sets = new List<Assignment>();
        do
        {
            string column = sql.ReadName();
            sql.Expect("=");
            sets.Add(new Assignment(column, sql.Accept("DEFAULT") ? null : ExpressionParser.Parse(sql)));
        } while (sql.Accept(","));
        List<SelectItem>? output = sql.Accept("OUTPUT") ? ParseList(sql) : null;
        if (sql.PeekIs("FROM"))
        {
            throw sql.Error("UPDATE ... FROM is not supported yet.");
        }

        SqlExpression? where = sql.Accept("WHERE") ? ExpressionParser.Parse(sql) : null;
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
        sql.Accept("FROM");
        string table = sql.ReadName();
        string? alias = sql.ReadAlias();
        List<SelectItem>? output = sql.Accept("OUTPUT") ? ParseList(sql) : null;
        SqlExpression? where = sql.Accept("WHERE") ? ExpressionParser.Parse(sql) : null;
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
        sql.Accept("TABLE");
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
            if (sql.Accept("*"))
            {
                items.Add(new SelectItem(new ColumnReference(line, null, "*"), null));
            }
            else if (sql.PeekIs("*", 1) && token.Length > 1 && token[^1] == '.' && !char.IsAsciiDigit(token[0]) && !SqlTokenReader.IsQuoted(token))
            {
                sql.Next();
                sql.Next();
                items.Add(new SelectItem(new ColumnReference(line, token[..^1].Split('.')[^1], "*"), null));
            }
            else if (sql.PeekIs(".", 1) && sql.PeekIs("*", 2))
            {
                sql.Next();
                sql.Next();
                sql.Next();
                items.Add(new SelectItem(new ColumnReference(line, SqlTokenReader.Unquote(token), "*"), null));
            }
            else
            {
                SqlExpression value = ExpressionParser.Parse(sql, aggregates: true);
                items.Add(new SelectItem(value, sql.ReadAlias()));
            }
        } while (sql.Accept(","));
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
        !sql.Accept("RETURNING") ? output
        : output is null ? ParseList(sql)
        : throw sql.Error("Use OUTPUT or RETURNING, not both.");
}
