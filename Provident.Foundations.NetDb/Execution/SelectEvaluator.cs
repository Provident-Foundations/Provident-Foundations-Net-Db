using System.Data;
using Provident.Foundations.NetDb.Evaluation;
using Provident.Foundations.NetDb.Schema;
using Provident.Foundations.NetDb.Syntax;
using Provident.Foundations.NetDb.Syntax.Expressions;
using Provident.Foundations.NetDb.Syntax.Statements;

namespace Provident.Foundations.NetDb.Execution;

/// <summary>
/// Runs SELECT statements.
/// </summary>
/// <param name="catalog">The tables.</param>
/// <param name="compiler">The script's expression compiler.</param>
/// <param name="cancellationToken">Cancels execution while scanning rows.</param>
internal sealed class SelectEvaluator(Catalog catalog, ExpressionCompiler compiler, CancellationToken cancellationToken = default)
{
    /// <summary>
    /// Runs a SELECT.
    /// </summary>
    /// <remarks>
    /// Rows are filtered, grouped, filtered again by HAVING, computed, sorted, made distinct and
    /// then cut by OFFSET and the limit, in that order.
    /// </remarks>
    /// <param name="s">The statement.</param>
    /// <returns>
    /// The selected rows, as a new table named for the table read, or <c>Result</c>.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The statement names something that does not exist, or a value cannot be computed.
    /// </exception>
    public DataTable Run(SelectStatement s)
    {
        cancellationToken.ThrowIfCancellationRequested();
        DataTable? table = s.Table is null && s.Subquery is null ? null : Source(s.Table, s.Subquery, s.Alias);
        compiler.Scope = ColumnScope.None;
        Evaluator? limit = compiler.CompileOptional(s.Limit);
        Evaluator? offset = compiler.CompileOptional(s.Offset);
        compiler.Scope = s.Joins.Count == 0 ? new ColumnScope(table, s.Alias) : JoinedScope(s);
        table = compiler.Scope.Table;
        List<CompiledColumn> items = compiler.Compile(s.Items);
        Evaluator? where = compiler.CompileOptional(s.Where);
        List<Evaluator> groupBy = s.GroupBy.Select(compiler.Compile).ToList();
        Evaluator? having = compiler.CompileOptional(s.Having);
        List<(int Item, Evaluator? Value, bool Descending, bool NullsFirst)> order = new List<(int Item, Evaluator? Value, bool Descending, bool NullsFirst)>();
        foreach (OrderItem key in s.OrderBy)
        {
            int item = ItemOf(key.Value, items);
            order.Add((item, item >= 0 ? null : compiler.Compile(key.Value), key.Descending, key.NullsFirst));
        }

        // Rows become groups: one per row, one per GROUP BY key, or one of every row for aggregates alone.
        List<DataRow[]> groups;
        if (table is null)
        {
            groups = where is null || SqlValues.IsTrue(where(ExpressionCompiler.NoRows)) ? [ExpressionCompiler.NoRows] : [];
        }
        else
        {
            IReadOnlyList<DataRow>? indexedRows = null;
            if (s.Joins.Count == 0 && s.Subquery is null
                && TryIndexedEquality(table, s.Where, out IReadOnlyList<DataRow> matches))
            {
                indexedRows = matches;
            }

            List<DataRow> rows = RowFilter.Matching(table, where, cancellationToken, indexedRows);
            DataRow[] one = new DataRow[1];
            groups = !s.IsGrouped ? rows.Select(row =>
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    return new[] { row };
                }).ToList()
                : groupBy.Count == 0 ? [rows.ToArray()]
                : rows.GroupBy(row =>
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        one[0] = row;
                        return groupBy.Select(key => key(one)).ToArray();
                    }, SqlValues.KeyComparer).Select(group => group.ToArray()).ToList();
        }
        if (having is not null)
        {
            groups = groups.Where(group =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                return SqlValues.IsTrue(having(group));
            }).ToList();
        }

        IEnumerable<(object?[] Values, object?[] Keys)> results = groups.Select(group =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            object?[] values = items.Select(item => item.Value(group)).ToArray();
            return (values, order.Select(o => o.Item >= 0 ? values[o.Item] : o.Value!(group)).ToArray());
        }).ToList();
        if (order.Count > 0)
        {
            results = results.OrderBy(r => r.Keys, Comparer<object?[]>.Create((x, y) =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                for (int k = 0; k < order.Count; k++)
                {
                    object? a = x![k], b = y![k];
                    int c = a is null || b is null
                        ? (a is null ? b is null ? 0 : -1 : 1) * (order[k].NullsFirst ? 1 : -1)
                        : SqlValues.Compare(a, b) * (order[k].Descending ? -1 : 1);
                    if (c != 0)
                    {
                        return c;
                    }
                }
                return 0;
            }));
        }

        if (s.Distinct)
        {
            HashSet<object?[]> seen = new HashSet<object?[]>(SqlValues.KeyComparer);
            results = results.Where(r =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                return seen.Add(r.Values);
            });
        }
        if (offset is not null)
        {
            results = results.Skip(RowCount(offset, "OFFSET"));
        }

        if (limit is not null)
        {
            results = results.Take(RowCount(limit, "The row limit"));
        }

        return ResultTable.Build(table?.TableName ?? "Result", items, results.Select(r =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            return r.Values;
        }).ToList());
    }

    private bool TryIndexedEquality(DataTable table, SqlExpression? condition, out IReadOnlyList<DataRow> rows)
    {
        if (condition is BinaryExpression { Operator: BinaryOperator.And } conjunction)
        {
            return TryIndexedEquality(table, conjunction.Left, out rows)
                || TryIndexedEquality(table, conjunction.Right, out rows);
        }

        if (condition is BinaryExpression { Operator: BinaryOperator.Equal } equality)
        {
            return TryIndexedEquality(table, equality.Left, equality.Right, out rows)
                || TryIndexedEquality(table, equality.Right, equality.Left, out rows);
        }

        rows = [];
        return false;
    }

    private bool TryIndexedEquality(DataTable table, SqlExpression columnExpression, SqlExpression valueExpression,
        out IReadOnlyList<DataRow> rows)
    {
        rows = [];
        if (columnExpression is not ColumnReference { IsStar: false } reference
            || valueExpression is not (Literal or Parameter))
        {
            return false;
        }

        (DataColumn column, _) = compiler.Scope.Resolve(reference);
        Evaluator value = compiler.Compile(valueExpression);
        return SqlIndexCatalog.TryGetEqualityRows(table, column, value(ExpressionCompiler.NoRows), out rows, cancellationToken);
    }

    /// <summary>
    /// Gets the table that a FROM or JOIN reads rows from.
    /// </summary>
    /// <remarks>
    /// A subquery is run to completion first, and its rows are read as a table named for its alias, or <c>Result</c>.
    /// It cannot see the columns of the statement that holds it.
    /// </remarks>
    /// <param name="name">The name of the stored table; ignored when there is a subquery.</param>
    /// <param name="subquery">The subquery, or null to read the stored table.</param>
    /// <param name="alias">The alias written after the table or subquery, or null.</param>
    /// <returns>
    /// The stored table, or the subquery's rows.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The table does not exist, or the subquery cannot be run.
    /// </exception>
    private DataTable Source(string? name, SelectStatement? subquery, string? alias)
    {
        if (subquery is null)
        {
            return catalog.Get(name!);
        }

        DataTable derived = Run(subquery);
        derived.TableName = alias ?? "Result";
        return derived;
    }

    /// <summary>
    /// Joins the statement's tables into one table of combined rows.
    /// </summary>
    /// <remarks>
    /// Each join is a nested loop unless a simple equality condition can use an index on the joined
    /// table's column. A LEFT join keeps each unmatched row once, with NULLs for the joined table's columns.
    /// </remarks>
    /// <param name="s">The statement, which has a FROM table or subquery and at least one join.</param>
    /// <returns>
    /// A scope over the combined rows, which are named for the FROM table.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// A table does not exist, or an ON condition cannot be computed.
    /// </exception>
    private ColumnScope JoinedScope(SelectStatement s)
    {
        DataTable first = Source(s.Table, s.Subquery, s.Alias);
        List<(DataTable Source, string? Alias)> tables = new List<(DataTable Source, string? Alias)> { (first, s.Alias) };
        tables.AddRange(s.Joins.Select(join => (Source(join.Table, join.Subquery, join.Alias), join.Alias)));

        List<ScopeSource> parts = new List<ScopeSource>();
        DataTable joined = new DataTable(first.TableName);
        foreach ((DataTable source, string? alias) in tables)
        {
            parts.Add(new ScopeSource(source, alias, joined.Columns.Count));
            foreach (DataColumn column in source.Columns)
            {
                joined.Columns.Add(new DataColumn($"Column{joined.Columns.Count}", column.DataType));
            }
        }

        int width = joined.Columns.Count;
        List<object[]> combos = first.LiveRows().Select(row =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Padded(row, parts[0], width);
        }).ToList();
        for (int k = 1; k < parts.Count; k++)
        {
            ScopeSource right = parts[k];
            JoinClause join = s.Joins[k - 1];
            compiler.Scope = new ColumnScope(joined, null, false, parts.Take(k + 1).ToList());
            Evaluator on = compiler.Compile(join.On);
            bool indexedJoin = TryIndexedJoin(join.On, compiler.Scope, right, out int leftOrdinal, out DataColumn rightColumn);
            var scratch = joined.NewRow();
            var group = new[] { scratch };
            List<object[]> next = new List<object[]>();
            foreach (object[] left in combos)
            {
                cancellationToken.ThrowIfCancellationRequested();
                bool matched = false;
                IEnumerable<DataRow> rightRows = right.Source.LiveRows();
                if (indexedJoin)
                {
                    object? key = left[leftOrdinal] is DBNull ? null : left[leftOrdinal];
                    if (SqlIndexCatalog.TryGetEqualityRows(right.Source, rightColumn, key,
                        out IReadOnlyList<DataRow> candidates, cancellationToken))
                    {
                        rightRows = candidates;
                    }
                }

                foreach (DataRow row in rightRows)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    object[] candidate = (object[])left.Clone();
                    Array.Copy(row.ItemArray, 0, candidate, right.Offset, right.Source.Columns.Count);
                    scratch.ItemArray = candidate;
                    if (SqlValues.IsTrue(on(group)))
                    {
                        next.Add(candidate);
                        matched = true;
                    }
                }

                if (!matched && join.Kind == JoinKind.Left)
                {
                    next.Add(left);
                }
            }

            combos = next;
        }

        foreach (object[] combo in combos)
        {
            cancellationToken.ThrowIfCancellationRequested();
            joined.Rows.Add(combo);
        }

        joined.AcceptChanges();
        return new ColumnScope(joined, null, false, parts);
    }

    private bool TryIndexedJoin(SqlExpression condition, ColumnScope scope, ScopeSource right,
        out int leftOrdinal, out DataColumn rightColumn)
    {
        if (condition is BinaryExpression { Operator: BinaryOperator.And } conjunction)
        {
            return TryIndexedJoin(conjunction.Left, scope, right, out leftOrdinal, out rightColumn)
                || TryIndexedJoin(conjunction.Right, scope, right, out leftOrdinal, out rightColumn);
        }

        if (condition is BinaryExpression { Operator: BinaryOperator.Equal } equality
            && TryIndexedJoinPair(equality.Left, equality.Right, scope, right, out leftOrdinal, out rightColumn))
        {
            return true;
        }

        if (condition is BinaryExpression { Operator: BinaryOperator.Equal } reversed
            && TryIndexedJoinPair(reversed.Right, reversed.Left, scope, right, out leftOrdinal, out rightColumn))
        {
            return true;
        }

        leftOrdinal = -1;
        rightColumn = null!;
        return false;
    }

    private static bool TryIndexedJoinPair(SqlExpression leftExpression, SqlExpression rightExpression,
        ColumnScope scope, ScopeSource right, out int leftOrdinal, out DataColumn rightColumn)
    {
        if (leftExpression is ColumnReference leftReference && rightExpression is ColumnReference rightReference)
        {
            DataColumn leftColumn = scope.Resolve(leftReference).Column;
            DataColumn joinedRightColumn = scope.Resolve(rightReference).Column;
            if (leftColumn.Ordinal < right.Offset && joinedRightColumn.Ordinal >= right.Offset
                && joinedRightColumn.Ordinal < right.Offset + right.Source.Columns.Count)
            {
                leftOrdinal = leftColumn.Ordinal;
                rightColumn = right.Source.Columns[joinedRightColumn.Ordinal - right.Offset]!;
                return true;
            }
        }

        leftOrdinal = -1;
        rightColumn = null!;
        return false;
    }

    /// <summary>
    /// Makes the first row of a join: the row's values, with NULLs for every column of the tables still to join.
    /// </summary>
    /// <param name="row">The row of the first table.</param>
    /// <param name="first">The first table's place in the joined table.</param>
    /// <param name="width">The number of columns in the joined table.</param>
    /// <returns>
    /// The values, in the joined table's column order.
    /// </returns>
    private static object[] Padded(DataRow row, ScopeSource first, int width)
    {
        object[] values = new object[width];
        Array.Fill(values, DBNull.Value);
        Array.Copy(row.ItemArray, 0, values, first.Offset, first.Source.Columns.Count);
        return values;
    }

    /// <summary>
    /// Finds the item of the select list that an ORDER BY key stands for.
    /// </summary>
    /// <param name="key">The key.</param>
    /// <param name="items">The compiled select list.</param>
    /// <returns>
    /// The item's index, or -1 when the key is an expression in its own right.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The key is a number that is not a position in the select list.
    /// </exception>
    private static int ItemOf(SqlExpression key, List<CompiledColumn> items) => key switch
    {
        Literal { Value: int n } when n >= 1 && n <= items.Count => n - 1,
        Literal { Value: not (null or string or bool) } number =>
            throw new InvalidOperationException($"ORDER BY {SqlValues.Text(number.Value)} is not a position in the select list."),
        Literal { Value: string name } => items.FindIndex(item => name.Equals(item.Name, StringComparison.OrdinalIgnoreCase)),
        ColumnReference { Qualifier: null } reference => items.FindIndex(item => reference.Name.Equals(item.Name, StringComparison.OrdinalIgnoreCase)),
        _ => -1,
    };

    /// <summary>
    /// Computes a row count such as TOP, LIMIT or OFFSET.
    /// </summary>
    /// <param name="value">The compiled count.</param>
    /// <param name="what">What it is, for the error message.</param>
    /// <returns>
    /// The count.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The count is NULL or negative.
    /// </exception>
    private static int RowCount(Evaluator value, string what) =>
        SqlValues.Cast(value(ExpressionCompiler.NoRows), typeof(int)) is int n && n >= 0
            ? n
            : throw new InvalidOperationException($"{what} must be a whole number, 0 or more.");
}
