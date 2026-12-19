using System.Data;
using Provident.Foundations.NetDb.Evaluation;
using Provident.Foundations.NetDb.Schema;
using Provident.Foundations.NetDb.Syntax;

namespace Provident.Foundations.NetDb.Execution;

/// <summary>
/// Runs the statements of one parsed script, in order, handing each to the executor for its kind.
/// </summary>
/// <remarks>
/// One runner serves one script on one thread, inside the read or write the caller holds. Its
/// statements share one set of parameter values and one SCOPE_IDENTITY().
/// </remarks>
internal sealed class ScriptRunner : IStatementVisitor<StatementResult>
{
    private readonly SelectEvaluator selects;
    private readonly RowChangeExecutor rows;
    private readonly DefinitionExecutor definitions;
    private readonly CancellationToken cancellationToken;
    private DataTable? lastResult;
    private int fetched;

    /// <summary>
    /// Prepares to run a script.
    /// </summary>
    /// <param name="catalog">The tables.</param>
    /// <param name="schema">Carries out schema changes.</param>
    /// <param name="parameters">The values of the script's parameters, by name without its @, ignoring case.</param>
    /// <param name="cancellationToken">Cancels the running script.</param>
    public ScriptRunner(Catalog catalog, IDatabaseSchema schema, IReadOnlyDictionary<string, object?> parameters,
        CancellationToken cancellationToken = default)
    {
        this.cancellationToken = cancellationToken;
        ScriptContext context = new ScriptContext(parameters);
        ExpressionCompiler compiler = new ExpressionCompiler(context);
        selects = new SelectEvaluator(catalog, compiler, cancellationToken);
        rows = new RowChangeExecutor(catalog, compiler, context, selects, cancellationToken);
        definitions = new DefinitionExecutor(catalog, schema);
    }

    /// <summary>
    /// Runs the statements, stopping at the first failure.
    /// </summary>
    /// <param name="script">The statements.</param>
    /// <returns>
    /// The rows of each statement that returned any (SELECT, OUTPUT, RETURNING), in order, and the
    /// number of rows inserted, updated and deleted.
    /// </returns>
    /// <exception cref="FormatException">
    /// A statement calls an unknown function, selects <c>*</c> without FROM, or gives a default
    /// that is not a value of its column's type; the message starts with the line.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// A statement cannot be carried out; the message starts with its line, and
    /// <see cref="Exception.InnerException"/> holds the original error.
    /// </exception>
    public (List<DataTable> Results, int Affected) Run(IEnumerable<SqlStatement> script)
    {
        List<DataTable> results = new List<DataTable>();
        int affected = 0;
        foreach (SqlStatement statement in script)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                StatementResult outcome = statement.Accept(this);
                affected += outcome.Rows;
                if (outcome.Output is not null)
                {
                    results.Add(outcome.Output);
                    if (statement is not FetchStatement)
                    {
                        lastResult = outcome.Output;
                        fetched = 0;
                    }
                }
            }
            catch (Exception e) when (e is InvalidOperationException or DataException or ArgumentException or ArithmeticException or InvalidCastException)
            {
                throw new InvalidOperationException($"Line {statement.Line}: {e.Message}", e);
            }
        }
        return (results, affected);
    }

    /// <inheritdoc/>
    public StatementResult Visit(SelectStatement node) => new(0, selects.Run(node));

    /// <inheritdoc/>
    public StatementResult Visit(InsertStatement node) => rows.Insert(node);

    /// <inheritdoc/>
    public StatementResult Visit(UpdateStatement node) => rows.Update(node);

    /// <inheritdoc/>
    public StatementResult Visit(DeleteStatement node) => rows.Delete(node);

    /// <inheritdoc/>
    public StatementResult Visit(CreateTableStatement node)
    {
        definitions.Create(node);
        return StatementResult.None;
    }

    /// <inheritdoc/>
    public StatementResult Visit(DropTableStatement node)
    {
        definitions.Drop(node);
        return StatementResult.None;
    }

    /// <inheritdoc/>
    public StatementResult Visit(AlterTableStatement node)
    {
        definitions.Alter(node);
        return StatementResult.None;
    }

    /// <inheritdoc/>
    public StatementResult Visit(CreateIndexStatement node)
    {
        definitions.CreateIndex(node);
        return StatementResult.None;
    }

    /// <inheritdoc/>
    public StatementResult Visit(DropIndexStatement node)
    {
        definitions.DropIndex(node);
        return StatementResult.None;
    }

    /// <inheritdoc/>
    public StatementResult Visit(CommentStatement node)
    {
        definitions.Comment(node);
        return StatementResult.None;
    }

    /// <inheritdoc/>
    public StatementResult Visit(FetchStatement node)
    {
        DataTable source = lastResult
            ?? throw new InvalidOperationException("FETCH needs an earlier statement in the script that returns rows.");
        int start = node.First ? 0 : fetched;
        int count = Math.Max(0, Math.Min(node.RowCount, source.Rows.Count - start));
        DataTable page = source.Clone();
        for (int k = 0; k < count; k++)
        {
            page.ImportRow(source.Rows[start + k]);
        }

        fetched = start + count;
        return new StatementResult(0, page);
    }
}
