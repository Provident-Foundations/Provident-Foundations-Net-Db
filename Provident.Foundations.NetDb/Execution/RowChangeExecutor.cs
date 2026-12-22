using System.Data;
using Provident.Foundations.NetDb.Evaluation;
using Provident.Foundations.NetDb.Schema;
using Provident.Foundations.NetDb.Syntax;
using Provident.Foundations.NetDb.Syntax.Statements;

namespace Provident.Foundations.NetDb.Execution;

/// <summary>
/// Runs the statements that change rows: INSERT, UPDATE and DELETE.
/// </summary>
/// <remarks>
/// Each row is checked against the keys as it changes, as PostgreSQL does. OUTPUT and RETURNING
/// lists may qualify columns with INSERTED and DELETED.
/// </remarks>
/// <param name="catalog">The tables.</param>
/// <param name="compiler">The script's expression compiler.</param>
/// <param name="context">The script's running state: the identity last inserted and the values before a change.</param>
/// <param name="selects">Runs the query of an INSERT ... SELECT.</param>
/// <param name="cancellationToken">Cancels execution between rows.</param>
internal sealed class RowChangeExecutor(Catalog catalog, ExpressionCompiler compiler, ScriptContext context, SelectEvaluator selects,
    CancellationToken cancellationToken = default)
{
    /// <summary>
    /// Runs an INSERT.
    /// </summary>
    /// <remarks>
    /// Without a column list the values fill every column, or every column but the identity when
    /// they are one fewer.
    /// </remarks>
    /// <param name="s">The statement.</param>
    /// <returns>
    /// The number of rows inserted, and the rows of its OUTPUT or RETURNING clause, if any.
    /// </returns>
    public StatementResult Insert(InsertStatement s)
    {
        DataTable table = catalog.Get(s.Table);
        DataColumn[]? columns = s.Columns is null ? null : table.ColumnsNamed(s.Columns);
        compiler.Scope = new ColumnScope(table, Pseudo: true);
        List<CompiledColumn>? output = s.Output is null ? null : compiler.Compile(s.Output);

        // Each source row is a list of values to compute, null meaning the column's default.
        List<Evaluator?[]> sources = new List<Evaluator?[]>();
        int width;
        if (s.Select is { } select)
        {
            DataTable selected = selects.Run(select);
            foreach (DataRow row in selected.Rows)
            {
                cancellationToken.ThrowIfCancellationRequested();
                sources.Add(row.ItemArray.Select(value => (Evaluator?)(_ => SqlValues.Value(value!))).ToArray());
            }

            width = selected.Columns.Count;
        }
        else
        {
            compiler.Scope = ColumnScope.None;
            sources.AddRange(s.Rows.Select(row => row.Select(compiler.CompileOptional).ToArray()));
            width = sources[0].Length;
        }

        DataColumn[] all = [.. table.Columns.Cast<DataColumn>()];
        DataColumn[] targets = columns ?? (width == 0 ? []
            : width == all.Length ? all
            : all.Where(c => !c.AutoIncrement).ToArray() is var settable && settable.Length == width ? settable
            : throw new InvalidOperationException($"Table '{table.TableName}' has {all.Length} columns but the INSERT gives {width} values."));
        if (sources.Any(source => source.Length != targets.Length) || (sources.Count == 0 && width != targets.Length))
        {
            throw new InvalidOperationException(
                $"The INSERT names {targets.Length} columns but gives {sources.FirstOrDefault(source => source.Length != targets.Length)?.Length ?? width} values.");
        }

        DataColumn? identity = all.FirstOrDefault(c => c.AutoIncrement);
        List<object?[]> outputs = new List<object?[]>();
        foreach (Evaluator?[] source in sources)
        {
            cancellationToken.ThrowIfCancellationRequested();
            DataRow row = table.NewRow();
            for (int i = 0; i < targets.Length; i++)
            {
                if (source[i] is { } value)
                {
                    row[targets[i]] = ColumnValues.ForColumn(value(ExpressionCompiler.NoRows), targets[i]);
                }
            }

            table.Rows.Add(row);
            if (identity is not null)
            {
                context.LastIdentity = row[identity];
            }

            if (output is not null)
            {
                outputs.Add(output.Select(item => item.Value([row])).ToArray());
            }
        }
        return new StatementResult(sources.Count, output is null ? null : ResultTable.Build(table.TableName, output, outputs));
    }

    /// <summary>
    /// Runs an UPDATE.
    /// </summary>
    /// <remarks>
    /// Every SET value is computed from the row as it was before the statement, so
    /// <c>SET a = b, b = a</c> swaps.
    /// </remarks>
    /// <param name="s">The statement.</param>
    /// <returns>
    /// The number of rows updated, and the rows of its OUTPUT or RETURNING clause, if any.
    /// </returns>
    public StatementResult Update(UpdateStatement s)
    {
        DataTable table = catalog.Get(s.Table);
        compiler.Scope = new ColumnScope(table, s.Alias, Pseudo: true);
        List<(DataColumn Column, Evaluator? Value)> sets = new List<(DataColumn Column, Evaluator? Value)>();
        foreach (Assignment assignment in s.Sets)
        {
            DataColumn column = table.ColumnNamed(assignment.Column);
            if (sets.Any(set => set.Column == column))
            {
                throw new InvalidOperationException($"Column '{column.ColumnName}' is set twice.");
            }

            sets.Add((column, compiler.CompileOptional(assignment.Value)));
        }
        List<CompiledColumn>? output = s.Output is null ? null : compiler.Compile(s.Output);
        Evaluator? where = compiler.CompileOptional(s.Where);

        List<DataRow> rows = RowFilter.Matching(table, where, cancellationToken);
        List<object?[]> outputs = new List<object?[]>();
        try
        {
            foreach (DataRow row in rows)
            {
                cancellationToken.ThrowIfCancellationRequested();
                DataRow[] group = [row];
                context.Before = output is null ? null : row.ItemArray;
                object[] values = sets.Select(set => set.Value is null
                    ? set.Column.DefaultValue
                    : ColumnValues.ForColumn(set.Value(group), set.Column)).ToArray();
                row.BeginEdit();
                try
                {
                    for (int i = 0; i < sets.Count; i++)
                    {
                        row[sets[i].Column] = values[i];
                    }

                    row.EndEdit();
                }
                catch
                {
                    if (row.HasVersion(DataRowVersion.Proposed))
                    {
                        row.CancelEdit();
                    }

                    throw;
                }
                if (output is not null)
                {
                    outputs.Add(output.Select(item => item.Value(group)).ToArray());
                }
            }
        }
        finally
        {
            context.Before = null;
        }
        return new StatementResult(rows.Count, output is null ? null : ResultTable.Build(table.TableName, output, outputs));
    }

    /// <summary>
    /// Runs a DELETE, or a TRUNCATE.
    /// </summary>
    /// <param name="s">The statement.</param>
    /// <returns>
    /// The number of rows deleted, and the rows of its OUTPUT or RETURNING clause, if any.
    /// </returns>
    public StatementResult Delete(DeleteStatement s)
    {
        DataTable table = catalog.Get(s.Table);
        compiler.Scope = new ColumnScope(table, s.Alias, Pseudo: true);
        List<CompiledColumn>? output = s.Output is null ? null : compiler.Compile(s.Output);
        Evaluator? where = compiler.CompileOptional(s.Where);

        int deleted = 0;
        List<object?[]> outputs = new List<object?[]>();
        try
        {
            foreach (DataRow row in RowFilter.Matching(table, where, cancellationToken))
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (row.RowState is DataRowState.Deleted or DataRowState.Detached)
                {
                    continue; // A cascading foreign key already deleted it.
                }

                if (output is not null)
                {
                    context.Before = row.ItemArray;
                    outputs.Add(output.Select(item => item.Value([row])).ToArray());
                }
                row.Delete();
                deleted++;
            }
        }
        finally
        {
            context.Before = null;
        }
        return new StatementResult(deleted, output is null ? null : ResultTable.Build(table.TableName, output, outputs));
    }
}
