using Provident.Foundations.NetDb.Syntax.Enumerations;
using Provident.Foundations.NetDb.Syntax.Expressions;
using Provident.Foundations.NetDb.Syntax.Statements;
using System.Globalization;

namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// Parses SQL expressions into syntax trees using recursive descent.
/// </summary>
/// <remarks>
/// Statement parsers use this class to turn tokens such as <c>price + 1</c> into
/// expression nodes with the appropriate precedence. The resulting tree is later visited
/// for compilation and evaluation rather than evaluated during parsing.
/// <code>
/// expr      := expr OR expr | expr AND expr | NOT expr | predicate
/// predicate := sum { = | &lt;&gt; | != | &lt; | &lt;= | &gt; | &gt;= } sum | sum IS [NOT] NULL
///            | sum [NOT] BETWEEN sum AND sum | sum [NOT] IN ( expr, ... )
///            | sum [NOT] { LIKE | ILIKE } sum [ESCAPE sum] | sum
/// sum       := sum { + | - | || } product | product
/// product   := product { * | / | % } unary | unary
/// unary     := { - | + } unary | primary [:: type]...
/// primary   := number | 'text' | N'text' | NULL | TRUE | FALSE | @name | :name | $name | ( expr )
///            | [t.]column | CASE [expr] WHEN expr THEN expr ... [ELSE expr] END
///            | CAST ( expr AS type ) | CONVERT ( type, expr [, style] ) | function ( [expr, ...] )
///            | COUNT(*) | { COUNT | SUM | AVG | MIN | MAX } ( [DISTINCT] expr )
///            | CURRENT_TIMESTAMP | CURRENT_DATE | @@IDENTITY
/// </code>
/// <para>
/// NOT before BETWEEN, IN or LIKE wraps the predicate in a NOT. Unary plus and parentheses leave no
/// node. Parsing rejects only what is malformed whatever the tables hold, such as an aggregate in a
/// WHERE clause; names are checked when the tree is compiled.
/// </para>
/// </remarks>
internal static class ExpressionParser
{
    /// <summary>
    /// Parses the expression that comes next.
    /// </summary>
    /// <param name="sql">The script, positioned at the expression.</param>
    /// <param name="aggregates">True where aggregates are allowed: select lists, HAVING and ORDER BY.</param>
    /// <returns>
    /// The expression's tree.
    /// </returns>
    /// <exception cref="FormatException">
    /// The expression is malformed, or holds an aggregate where none is allowed.
    /// </exception>
    public static SqlExpression Parse(SqlTokenReader sql, bool aggregates = false) => Or(sql, aggregates);

    /// <summary>
    /// Parses a single term, such as the count after TOP or LIMIT: a value, a parameter, or an
    /// expression in parentheses, possibly signed.
    /// </summary>
    /// <param name="sql">The script, positioned at the term.</param>
    /// <returns>
    /// The term's tree.
    /// </returns>
    /// <exception cref="FormatException">
    /// The term is malformed.
    /// </exception>
    public static SqlExpression ParseTerm(SqlTokenReader sql) => Unary(sql, false);

    /// <summary>
    /// expr OR expr ...
    /// </summary>
    /// <param name="sql">The script.</param>
    /// <param name="aggregates">True where aggregates are allowed.</param>
    /// <returns>
    /// The tree.
    /// </returns>
    private static SqlExpression Or(SqlTokenReader sql, bool aggregates)
    {
        SqlExpression left = And(sql, aggregates);
        for (int line = sql.Line; sql.Accept(SyntaxConstants.Keywords.Or); line = sql.Line)
        {
            left = new BinaryExpression(line, BinaryOperator.Or, left, And(sql, aggregates));
        }

        return left;
    }

    /// <summary>
    /// expr AND expr ...
    /// </summary>
    /// <param name="sql">The script.</param>
    /// <param name="aggregates">True where aggregates are allowed.</param>
    /// <returns>
    /// The tree.
    /// </returns>
    private static SqlExpression And(SqlTokenReader sql, bool aggregates)
    {
        SqlExpression left = Not(sql, aggregates);
        for (int line = sql.Line; sql.Accept(SyntaxConstants.Keywords.And); line = sql.Line)
        {
            left = new BinaryExpression(line, BinaryOperator.And, left, Not(sql, aggregates));
        }

        return left;
    }

    /// <summary>
    /// NOT expr, or a predicate.
    /// </summary>
    /// <param name="sql">The script.</param>
    /// <param name="aggregates">True where aggregates are allowed.</param>
    /// <returns>
    /// The tree.
    /// </returns>
    private static SqlExpression Not(SqlTokenReader sql, bool aggregates)
    {
        int line = sql.Line;
        return sql.Accept(SyntaxConstants.Keywords.Not) ? new UnaryExpression(line, UnaryOperator.Not, Not(sql, aggregates)) : Predicate(sql, aggregates);
    }

    /// <summary>
    /// A comparison, IS NULL, BETWEEN, IN or LIKE, or a plain sum.
    /// </summary>
    /// <param name="sql">The script.</param>
    /// <param name="aggregates">True where aggregates are allowed.</param>
    /// <returns>
    /// The tree.
    /// </returns>
    private static SqlExpression Predicate(SqlTokenReader sql, bool aggregates)
    {
        SqlExpression left = Sum(sql, aggregates);
        int line = sql.Line;
        if (sql.Accept(SyntaxConstants.Keywords.Is))
        {
            bool negated = sql.Accept(SyntaxConstants.Keywords.Not);
            sql.Expect(SyntaxConstants.Keywords.Null);
            return new IsNullExpression(line, left, negated);
        }
        BinaryOperator? comparison = sql.Peek() switch
        {
            SyntaxConstants.Tokens.EqualSign => BinaryOperator.Equal,
            SyntaxConstants.Tokens.NotEqual or SyntaxConstants.Tokens.BangEquals => BinaryOperator.NotEqual,
            SyntaxConstants.Tokens.LessThan => BinaryOperator.Less,
            SyntaxConstants.Tokens.LessThanOrEqual => BinaryOperator.LessOrEqual,
            SyntaxConstants.Tokens.GreaterThan => BinaryOperator.Greater,
            SyntaxConstants.Tokens.GreaterThanOrEqual => BinaryOperator.GreaterOrEqual,
            _ => null,
        };
        if (comparison is { } op)
        {
            sql.Next();
            return new BinaryExpression(line, op, left, Sum(sql, aggregates));
        }

        bool not = sql.PeekIs(SyntaxConstants.Keywords.Not) && (sql.PeekIs(SyntaxConstants.Keywords.Between, 1) || sql.PeekIs(SyntaxConstants.Keywords.In, 1) || sql.PeekIs(SyntaxConstants.Keywords.Like, 1) || sql.PeekIs(SyntaxConstants.Keywords.Ilike, 1));
        if (not)
        {
            sql.Next();
        }

        SqlExpression result;
        if (sql.Accept(SyntaxConstants.Keywords.Between))
        {
            SqlExpression low = Sum(sql, aggregates);
            sql.Expect(SyntaxConstants.Keywords.And);
            result = new BetweenExpression(line, left, low, Sum(sql, aggregates));
        }
        else if (sql.Accept(SyntaxConstants.Keywords.In))
        {
            sql.Expect(SyntaxConstants.Tokens.OpenParenthesis);
            if (sql.PeekIs(SyntaxConstants.Keywords.Select))
            {
                throw sql.Error(SyntaxConstants.Diagnostics.SubqueriesAreNotSupported);
            }

            List<SqlExpression> items = new List<SqlExpression>();
            do
            {
                items.Add(Or(sql, aggregates));
            }
            while (sql.Accept(SyntaxConstants.Tokens.Comma));
            sql.Expect(SyntaxConstants.Tokens.CloseParenthesis);
            result = new InExpression(line, left, items);
        }
        else if (sql.Accept(SyntaxConstants.Keywords.Like) || sql.Accept(SyntaxConstants.Keywords.Ilike))
        {
            SqlExpression pattern = Sum(sql, aggregates);
            result = new LikeExpression(line, left, pattern, sql.Accept(SyntaxConstants.Keywords.Escape) ? Sum(sql, aggregates) : null);
        }
        else
        {
            return left;
        }

        return not ? new UnaryExpression(line, UnaryOperator.Not, result) : result;
    }

    /// <summary>
    /// product { + | - | || } product ...
    /// </summary>
    /// <param name="sql">The script.</param>
    /// <param name="aggregates">True where aggregates are allowed.</param>
    /// <returns>
    /// The tree.
    /// </returns>
    private static SqlExpression Sum(SqlTokenReader sql, bool aggregates)
    {
        SqlExpression left = Product(sql, aggregates);
        while (sql.Peek() is SyntaxConstants.Tokens.Plus or SyntaxConstants.Tokens.Minus or SyntaxConstants.Tokens.Concatenate)
        {
            int line = sql.Line;
            BinaryOperator op = sql.Next() switch
            {
                SyntaxConstants.Tokens.Plus => BinaryOperator.Add,
                SyntaxConstants.Tokens.Minus => BinaryOperator.Subtract,
                _ => BinaryOperator.Concatenate
            };
            left = new BinaryExpression(line, op, left, Product(sql, aggregates));
        }
        return left;
    }

    /// <summary>
    /// unary { * | / | % } unary ...
    /// </summary>
    /// <param name="sql">The script.</param>
    /// <param name="aggregates">True where aggregates are allowed.</param>
    /// <returns>
    /// The tree.
    /// </returns>
    private static SqlExpression Product(SqlTokenReader sql, bool aggregates)
    {
        SqlExpression left = Unary(sql, aggregates);
        while (sql.Peek() is SyntaxConstants.Tokens.Star or SyntaxConstants.Tokens.Slash or SyntaxConstants.Tokens.Percent)
        {
            int line = sql.Line;
            BinaryOperator op = sql.Next() switch
            {
                SyntaxConstants.Tokens.Star => BinaryOperator.Multiply,
                SyntaxConstants.Tokens.Slash => BinaryOperator.Divide,
                _ => BinaryOperator.Modulo
            };
            left = new BinaryExpression(line, op, left, Unary(sql, aggregates));
        }
        return left;
    }

    /// <summary>
    /// A signed term, or a primary with any number of PostgreSQL <c>::type</c> casts.
    /// </summary>
    /// <param name="sql">The script.</param>
    /// <param name="aggregates">True where aggregates are allowed.</param>
    /// <returns>
    /// The tree.
    /// </returns>
    private static SqlExpression Unary(SqlTokenReader sql, bool aggregates)
    {
        int line = sql.Line;
        if (sql.Peek() is SyntaxConstants.Tokens.Minus or SyntaxConstants.Tokens.Plus)
        {
            bool minus = sql.Next() == SyntaxConstants.Tokens.Minus;
            SqlExpression operand = Unary(sql, aggregates);
            return minus ? new UnaryExpression(line, UnaryOperator.Negate, operand) : operand;
        }
        SqlExpression value = Primary(sql, aggregates);
        while (sql.Accept(SyntaxConstants.Tokens.DoubleColon))
        {
            value = new CastExpression(line, value, TypeParser.Parse(sql));
        }

        return value;
    }

    /// <summary>
    /// A value, parameter, column, parenthesised expression, CASE, CAST, CONVERT or function call.
    /// </summary>
    /// <param name="sql">The script.</param>
    /// <param name="aggregates">True where aggregates are allowed.</param>
    /// <returns>
    /// The tree.
    /// </returns>
    private static SqlExpression Primary(SqlTokenReader sql, bool aggregates)
    {
        int line = sql.Line;
        string token = sql.Peek();
        if (token.Length == 0)
        {
            throw sql.Error(SyntaxConstants.Diagnostics.ExpectedAValueButTheStatementEnded);
        }

        if (sql.Accept(SyntaxConstants.Tokens.OpenParenthesis))
        {
            if (sql.PeekIs(SyntaxConstants.Keywords.Select))
            {
                throw sql.Error(SyntaxConstants.Diagnostics.SubqueriesAreNotSupported);
            }

            SqlExpression inner = Or(sql, aggregates);
            sql.Expect(SyntaxConstants.Tokens.CloseParenthesis);
            return inner;
        }
        if (token[0] == '\'')
        {
            return new Literal(line, SqlTokenReader.Unquote(sql.Next()));
        }

        if (token is SyntaxConstants.Keywords.N or SyntaxConstants.Tokens.NationalStringPrefixLower && sql.Peek(1).StartsWith('\''))
        {
            sql.Next();
            return new Literal(line, SqlTokenReader.Unquote(sql.Next()));
        }
        if (char.IsAsciiDigit(token[0]) || (token[0] == '.' && token.Length > 1 && char.IsAsciiDigit(token[1])))
        {
            return Number(sql);
        }

        if (token.Equals(SyntaxConstants.Tokens.Identity, StringComparison.OrdinalIgnoreCase))
        {
            sql.Next();
            return new FunctionCall(line, SyntaxConstants.Tokens.Identity, [], false);
        }
        if (token.Length > 1 && token[0] is '@' or ':' or '$')
        {
            return new Parameter(line, sql.Next());
        }

        if (!SqlTokenReader.IsQuoted(token))
        {
            switch (token.ToUpperInvariant())
            {
                case SyntaxConstants.Keywords.Null:
                    sql.Next();
                    return new Literal(line, null);
                case SyntaxConstants.Keywords.True or SyntaxConstants.Keywords.False:
                    return new Literal(line, sql.Next().Equals(SyntaxConstants.Keywords.True, StringComparison.OrdinalIgnoreCase));
                case SyntaxConstants.Keywords.Case:
                    return Case(sql, aggregates);
                case SyntaxConstants.Keywords.Cast or SyntaxConstants.Keywords.Convert when sql.PeekIs(SyntaxConstants.Tokens.OpenParenthesis, 1):
                    return Cast(sql, aggregates);
                case SyntaxConstants.Keywords.CurrentTimestamp or SyntaxConstants.Keywords.Localtimestamp or SyntaxConstants.Keywords.CurrentDate when !sql.PeekIs(SyntaxConstants.Tokens.OpenParenthesis, 1):
                    return new FunctionCall(line, sql.Next().ToUpperInvariant(), [], false);
                case SyntaxConstants.Keywords.Exists when sql.PeekIs(SyntaxConstants.Tokens.OpenParenthesis, 1) && sql.PeekIs(SyntaxConstants.Keywords.Select, 2):
                    sql.Next();
                    sql.Next();
                    sql.Next();
                    SelectStatement query = QueryParser.ParseSelect(sql, line);
                    sql.Expect(SyntaxConstants.Tokens.CloseParenthesis);
                    return new ExistsExpression(line, query);
                case SyntaxConstants.Keywords.Exists:
                    throw sql.Error(SyntaxConstants.Diagnostics.SubqueriesAreNotSupported);
            }
            if (sql.PeekIs(SyntaxConstants.Tokens.OpenParenthesis, 1))
            {
                return Call(sql, aggregates);
            }

            if (SqlTokenReader.Keywords.Contains(token))
            {
                throw sql.Error(string.Format(SyntaxConstants.Diagnostics.ExpectedAValueButFound0, token));
            }
        }
        List<string> parts = sql.ReadNameParts();
        return new ColumnReference(line, parts.Count > 1 ? parts[^2] : null, parts[^1]);
    }

    /// <summary>
    /// A number as written: an <see cref="int"/>, else a <see cref="long"/>, else a <see cref="decimal"/>;
    /// with a point, a <see cref="decimal"/>; with an exponent, a <see cref="double"/>.
    /// </summary>
    /// <param name="sql">The script, positioned at the number.</param>
    /// <returns>
    /// The literal.
    /// </returns>
    private static Literal Number(SqlTokenReader sql)
    {
        const NumberStyles Plain = NumberStyles.AllowDecimalPoint;
        CultureInfo invariant = CultureInfo.InvariantCulture;
        int line = sql.Line;
        string token = sql.Next();
        object? value =
            token.Contains('e') || token.Contains('E') ? double.TryParse(token, NumberStyles.Float, invariant, out double d) ? d : null
            : token.Contains('.') ? decimal.TryParse(token, Plain, invariant, out decimal m) ? m : null
            : int.TryParse(token, NumberStyles.None, invariant, out int i) ? i
            : long.TryParse(token, NumberStyles.None, invariant, out long l) ? l
            : decimal.TryParse(token, NumberStyles.None, invariant, out decimal big) ? big
            : null;
        return value is null ? throw sql.Error(string.Format(SyntaxConstants.Diagnostics.Value0IsNotANumber, token)) : new Literal(line, value);
    }

    /// <summary>
    /// CASE [operand] WHEN ... THEN ... [ELSE ...] END.
    /// </summary>
    /// <param name="sql">The script, positioned at CASE.</param>
    /// <param name="aggregates">True where aggregates are allowed.</param>
    /// <returns>
    /// The tree.
    /// </returns>
    private static CaseExpression Case(SqlTokenReader sql, bool aggregates)
    {
        int line = sql.Line;
        sql.Expect(SyntaxConstants.Keywords.Case);
        SqlExpression? operand = sql.PeekIs(SyntaxConstants.Keywords.When) ? null : Or(sql, aggregates);
        List<CaseArm> arms = new List<CaseArm>();
        while (sql.Accept(SyntaxConstants.Keywords.When))
        {
            SqlExpression when = Or(sql, aggregates);
            sql.Expect(SyntaxConstants.Keywords.Then);
            arms.Add(new CaseArm(when, Or(sql, aggregates)));
        }
        if (arms.Count == 0)
        {
            throw sql.Error(SyntaxConstants.Diagnostics.CaseNeedsAtLeastOneWhen);
        }

        SqlExpression? otherwise = sql.Accept(SyntaxConstants.Keywords.Else) ? Or(sql, aggregates) : null;
        sql.Expect(SyntaxConstants.Keywords.End);
        return new CaseExpression(line, operand, arms, otherwise);
    }

    /// <summary>
    /// CAST ( expr AS type ) or CONVERT ( type, expr [, style] ); the style is read and dropped.
    /// </summary>
    /// <param name="sql">The script, positioned at CAST or CONVERT.</param>
    /// <param name="aggregates">True where aggregates are allowed.</param>
    /// <returns>
    /// The tree.
    /// </returns>
    private static CastExpression Cast(SqlTokenReader sql, bool aggregates)
    {
        int line = sql.Line;
        bool cast = sql.Next().Equals(SyntaxConstants.Keywords.Cast, StringComparison.OrdinalIgnoreCase);
        sql.Expect(SyntaxConstants.Tokens.OpenParenthesis);
        SqlExpression operand;
        ColumnType type;
        if (cast)
        {
            operand = Or(sql, aggregates);
            sql.Expect(SyntaxConstants.Keywords.As);
            type = TypeParser.Parse(sql);
        }
        else
        {
            type = TypeParser.Parse(sql);
            sql.Expect(SyntaxConstants.Tokens.Comma);
            operand = Or(sql, aggregates);
            if (sql.Accept(SyntaxConstants.Tokens.Comma))
            {
                Or(sql, false);
            }
        }
        sql.Expect(SyntaxConstants.Tokens.CloseParenthesis);
        return new CastExpression(line, operand, type);
    }

    /// <summary>
    /// A call: name ( [DISTINCT | ALL] args ), or COUNT(*).
    /// </summary>
    /// <param name="sql">The script, positioned at the function's name.</param>
    /// <param name="aggregates">True where aggregates are allowed.</param>
    /// <returns>
    /// The tree.
    /// </returns>
    private static FunctionCall Call(SqlTokenReader sql, bool aggregates)
    {
        int line = sql.Line;
        string name = sql.Next().ToUpperInvariant();
        sql.Expect(SyntaxConstants.Tokens.OpenParenthesis);
        if (FunctionCall.IsAggregateName(name))
        {
            if (!aggregates)
            {
                throw sql.Error(string.Format(SyntaxConstants.Diagnostics.Value0CannotBeUsedHereAggregatesBelongInASelectListHavingOrOrderBy, name));
            }

            if (name == SyntaxConstants.Keywords.Count && sql.Accept(SyntaxConstants.Tokens.Star))
            {
                sql.Expect(SyntaxConstants.Tokens.CloseParenthesis);
                return new FunctionCall(line, name, [], false);
            }
            bool distinct = sql.Accept(SyntaxConstants.Keywords.Distinct);
            if (!distinct)
            {
                sql.Accept(SyntaxConstants.Keywords.All);
            }

            SqlExpression argument = Or(sql, false);
            sql.Expect(SyntaxConstants.Tokens.CloseParenthesis);
            return new FunctionCall(line, name, [argument], distinct);
        }

        List<SqlExpression> args = new List<SqlExpression>();
        if (!sql.Accept(SyntaxConstants.Tokens.CloseParenthesis))
        {
            do
            {
                args.Add(Or(sql, aggregates));
            }
            while (sql.Accept(SyntaxConstants.Tokens.Comma));
            sql.Expect(SyntaxConstants.Tokens.CloseParenthesis);
        }
        return new FunctionCall(line, name, args, false);
    }
}
