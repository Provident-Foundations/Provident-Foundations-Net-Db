using System.Data;
using System.Text.RegularExpressions;
using Provident.Foundations.NetDb.Execution;
using Provident.Foundations.NetDb.Syntax;
using Provident.Foundations.NetDb.Syntax.Enumerations;
using Provident.Foundations.NetDb.Syntax.Expressions;
using Provident.Foundations.NetDb.Syntax.Statements;

namespace Provident.Foundations.NetDb.Evaluation;

/// <summary>
/// Compiles expression trees into <see cref="Evaluator"/>s, against a <see cref="ColumnScope"/>.
/// </summary>
/// <remarks>
/// The values' rules are those of <see cref="SqlValues"/>, the functions' those of
/// <see cref="ScalarFunctions"/> and <see cref="Aggregates"/>. Compiled expressions capture what
/// they read while being compiled (parameter values, the time of GETDATE), except what
/// <see cref="ScriptContext"/> holds, which they read when they run. Aggregates read every row of
/// the group; a column outside GROUP BY in an aggregate query takes the value of some row of its
/// group, as in SQLite, rather than being refused.
/// </remarks>
/// <param name="context">The script's parameters and running state.</param>
internal sealed class ExpressionCompiler(ScriptContext context) : IExpressionVisitor<Evaluator>
{
    /// <summary>
    /// The empty group, for expressions that read no table.
    /// </summary>
    public static readonly DataRow[] NoRows = [];

    private IReadOnlyList<ColumnScope> _outers = [];
    private int _outerReads;

    /// <summary>
    /// Runs the subqueries of EXISTS; set once the evaluator that owns this compiler exists.
    /// </summary>
    public SelectEvaluator? Selects
    {
        get; set;
    }

    /// <summary>
    /// The table that column names in expressions compiled from now on refer to.
    /// </summary>
    public ColumnScope Scope { get; set; } = ColumnScope.None;

    /// <summary>
    /// Compiles an expression.
    /// </summary>
    /// <param name="node">The expression's tree.</param>
    /// <returns>
    /// The compiled expression.
    /// </returns>
    /// <exception cref="FormatException">
    /// It calls a function that does not exist, or not with that many arguments.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// It names a column or table that is not in scope, or a parameter that has no value.
    /// </exception>
    public Evaluator Compile(SqlExpression node) => node.Accept(this);

    /// <summary>
    /// Compiles an expression that may be absent.
    /// </summary>
    /// <param name="node">The expression's tree, or null.</param>
    /// <returns>
    /// The compiled expression, or null.
    /// </returns>
    public Evaluator? CompileOptional(SqlExpression? node) => node?.Accept(this);

    /// <summary>
    /// Compiles a select list, or the list of an OUTPUT or RETURNING clause, expanding <c>*</c>.
    /// </summary>
    /// <param name="items">The items.</param>
    /// <returns>
    /// The result's columns.
    /// </returns>
    /// <exception cref="FormatException">
    /// An item is <c>*</c> and no table is in scope, or calls an unknown function.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// An item names a column or table that is not in scope, or a parameter that has no value.
    /// </exception>
    public List<CompiledColumn> Compile(IEnumerable<SelectItem> items)
    {
        List<CompiledColumn> compiled = new List<CompiledColumn>();
        foreach (SelectItem item in items)
        {
            if (item.Value is ColumnReference { IsStar: true } star)
            {
                (IReadOnlyList<(string Name, DataColumn Column)> columns, bool before) = Scope.Expand(star);
                compiled.AddRange(columns.Select(c => new CompiledColumn(c.Name, Reference(c.Column, before), c.Column.DataType)));
            }
            else if (item.Value is ColumnReference reference && (_outers.Count == 0 || Scope.Contains(reference)))
            {
                (DataColumn column, bool before) = Scope.Resolve(reference);
                compiled.Add(new CompiledColumn(item.Alias ?? reference.Name, Reference(column, before), column.DataType));
            }
            else
            {
                compiled.Add(new CompiledColumn(item.Alias, Compile(item.Value), null));
            }
        }

        return compiled;
    }

    /// <inheritdoc/>
    public Evaluator Visit(Literal node) => Constant(node.Value);

    /// <inheritdoc/>
    public Evaluator Visit(Parameter node) => context.Parameters.TryGetValue(node.Name[1..], out object? value)
        ? Constant(value)
        : throw new InvalidOperationException($"Parameter {node.Name} has no value.");

    /// <inheritdoc/>
    public Evaluator Visit(ColumnReference node)
    {
        if (_outers.Count > 0 && !Scope.Contains(node))
        {
            for (int depth = 0; depth < _outers.Count; depth++)
            {
                if (_outers[depth].Contains(node))
                {
                    (DataColumn outerColumn, bool outerBefore) = _outers[depth].Resolve(node);
                    return OuterReference(outerColumn, outerBefore, depth);
                }
            }
        }

        (DataColumn column, bool before) = Scope.Resolve(node);
        return Reference(column, before);
    }

    /// <inheritdoc/>
    public Evaluator Visit(UnaryExpression node)
    {
        Evaluator x = Compile(node.Operand);
        return node.Operator == UnaryOperator.Not
            ? g => SqlValues.Not(x(g))
            : g => SqlValues.Arithmetic(BinaryOperator.Multiply, x(g), -1);
    }

    /// <inheritdoc/>
    public Evaluator Visit(BinaryExpression node)
    {
        Evaluator x = Compile(node.Left), y = Compile(node.Right);
        BinaryOperator op = node.Operator;
        return op switch
        {
            BinaryOperator.Or => g => SqlValues.Or(SqlValues.Truth(x(g)), () => SqlValues.Truth(y(g))),
            BinaryOperator.And => g => SqlValues.And(SqlValues.Truth(x(g)), () => SqlValues.Truth(y(g))),
            >= BinaryOperator.Equal and <= BinaryOperator.GreaterOrEqual => g => SqlValues.Comparison(op, x(g), y(g)),
            _ => g => SqlValues.Arithmetic(op, x(g), y(g)),
        };
    }

    /// <inheritdoc/>
    public Evaluator Visit(IsNullExpression node)
    {
        Evaluator x = Compile(node.Operand);
        object hit = node.Negated ? SqlValues.False : SqlValues.True, miss = node.Negated ? SqlValues.True : SqlValues.False;
        return g => x(g) is null ? hit : miss;
    }

    /// <inheritdoc/>
    public Evaluator Visit(BetweenExpression node)
    {
        Evaluator x = Compile(node.Value), low = Compile(node.Low), high = Compile(node.High);
        return g =>
        {
            object? value = x(g);
            return SqlValues.And(SqlValues.Truth(SqlValues.Comparison(BinaryOperator.GreaterOrEqual, value, low(g))),
                () => SqlValues.Truth(SqlValues.Comparison(BinaryOperator.LessOrEqual, value, high(g))));
        };
    }

    /// <inheritdoc/>
    public Evaluator Visit(InExpression node)
    {
        Evaluator x = Compile(node.Value);
        Evaluator[] list = node.Items.Select(Compile).ToArray();
        return g =>
        {
            if (x(g) is not { } value)
            {
                return null;
            }

            bool unknown = false;
            foreach (Evaluator item in list)
            {
                if (item(g) is not { } candidate)
                {
                    unknown = true;
                }
                else if (SqlValues.Compare(value, candidate) == 0)
                {
                    return SqlValues.True;
                }
            }

            return unknown ? null : SqlValues.False;
        };
    }

    /// <inheritdoc/>
    public Evaluator Visit(ExistsExpression node)
    {
        SelectEvaluator selects = Selects ?? throw new InvalidOperationException("Subqueries cannot be run here.");

        // One row is enough to answer, unless the query already limits its rows.
        SelectStatement query = node.Query.Limit is null && node.Query.Offset is null
            ? node.Query with { Limit = new Literal(node.Line, 1) }
            : node.Query;
        ColumnScope[] outers = _outers.Prepend(Scope).ToArray();
        object? cached = null;
        return g =>
        {
            if (cached is not null)
            {
                return cached;
            }

            (ColumnScope scope, IReadOnlyList<ColumnScope> savedOuters, int reads) = (Scope, _outers, _outerReads);
            (_outers, Scope) = (outers, ColumnScope.None);
            context.OuterGroups.Add(g);
            try
            {
                object result = selects.Run(query).Rows.Count > 0 ? SqlValues.True : SqlValues.False;

                // A subquery that read nothing of the statement around it gives the same answer for every row.
                if (_outerReads == reads)
                {
                    cached = result;
                }

                return result;
            }
            finally
            {
                context.OuterGroups.RemoveAt(context.OuterGroups.Count - 1);
                (_outers, Scope) = (savedOuters, scope);
            }
        };
    }

    /// <inheritdoc/>
    public Evaluator Visit(LikeExpression node)
    {
        Evaluator x = Compile(node.Value), pattern = Compile(node.Pattern);
        Evaluator? escape = CompileOptional(node.Escape);
        string? lastPattern = null, lastEscape = null;
        Regex? regex = null;
        return g =>
        {
            if (x(g) is not { } value || pattern(g) is not { } p)
            {
                return null;
            }

            string text = SqlValues.Text(p);
            string? esc = escape?.Invoke(g) is { } e ? SqlValues.Text(e) : null;
            if (regex is null || text != lastPattern || esc != lastEscape)
            {
                (regex, lastPattern, lastEscape) = (LikePattern.ToRegex(text, esc), text, esc);
            }

            return regex.IsMatch(SqlValues.Text(value)) ? SqlValues.True : SqlValues.False;
        };
    }

    /// <inheritdoc/>
    public Evaluator Visit(FunctionCall node)
    {
        if (node.IsAggregate)
        {
            return Aggregates.Bind(node.Name, node.Arguments.Count == 0 ? null : Compile(node.Arguments[0]), node.Distinct);
        }

        Evaluator[] args = node.Arguments.Select(Compile).ToArray();
        int n = args.Length;
        return ScalarFunctions.Bind(node.Name, args, () => context.LastIdentity)
            ?? throw new FormatException($"Line {node.Line}: Unknown function {node.Name} with {n} argument{(n == 1 ? "" : "s")}.");
    }

    /// <inheritdoc/>
    public Evaluator Visit(CaseExpression node)
    {
        Evaluator? operand = CompileOptional(node.Operand);
        (Evaluator When, Evaluator Then)[] arms = node.Arms.Select(arm => (Compile(arm.When), Compile(arm.Then))).ToArray();
        Evaluator? otherwise = CompileOptional(node.Else);
        return g =>
        {
            object? subject = operand?.Invoke(g);
            foreach ((Evaluator when, Evaluator then) in arms)
            {
                if (operand is null
                        ? SqlValues.IsTrue(when(g))
                        : subject is not null && when(g) is { } candidate && SqlValues.Compare(subject, candidate) == 0)
                {
                    return then(g);
                }
            }

            return otherwise?.Invoke(g);
        };
    }

    /// <inheritdoc/>
    public Evaluator Visit(CastExpression node)
    {
        Evaluator value = Compile(node.Operand);
        ColumnType type = node.Type;
        return g => SqlValues.Cast(value(g), type.ClrType, type.MaxLength);
    }

    /// <summary>
    /// Compiles a reference to a column of the statement around a subquery.
    /// </summary>
    /// <param name="column">The column.</param>
    /// <param name="before">True to read the value from <see cref="ScriptContext.Before"/>, for DELETED.</param>
    /// <param name="depth">How many statements out the column's table is: 0 for the one holding the subquery.</param>
    /// <returns>
    /// The compiled reference.
    /// </returns>
    private Evaluator OuterReference(DataColumn column, bool before, int depth)
    {
        _outerReads++;
        if (before)
        {
            return Reference(column, true);
        }

        return _ =>
        {
            DataRow[] outer = context.OuterGroups[context.OuterGroups.Count - 1 - depth];
            return outer.Length == 0 ? null : SqlValues.Value(outer[0][column]);
        };
    }

    /// <summary>
    /// Compiles a reference to a column of the table in scope.
    /// </summary>
    /// <param name="column">The column.</param>
    /// <param name="before">True to read the value from <see cref="ScriptContext.Before"/>, for DELETED.</param>
    /// <returns>
    /// The compiled reference.
    /// </returns>
    private Evaluator Reference(DataColumn column, bool before)
    {
        if (!before)
        {
            return g => g.Length == 0 ? null : SqlValues.Value(g[0][column]);
        }

        int ordinal = column.Ordinal;
        return _ => context.Before is { } values
            ? SqlValues.Value(values[ordinal]!)
            : throw new InvalidOperationException("DELETED values exist only in UPDATE and DELETE.");
    }

    /// <summary>
    /// Compiles a value that never changes.
    /// </summary>
    /// <param name="value">The value, or null.</param>
    /// <returns>
    /// The compiled constant.
    /// </returns>
    private static Evaluator Constant(object? value) => _ => value;
}
