using System.Data;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;
using Provident.Foundations.NetDb.Syntax;
using Provident.Foundations.NetDb.Syntax.Statements;

namespace Provident.Foundations.NetDb.Data;

/// <summary>
/// A SQL script to run on a <see cref="NetDbConnection"/>.
/// </summary>
/// <remarks>
/// <para>
/// The script may hold any statements <see cref="Provident.Foundations.NetDb.Database.Execute"/> runs.
/// A script made only of SELECTs runs alongside other readers; any other is one write. See
/// <see cref="ITransactionalDatabase"/> for write failure behavior. <see cref="CommandType.TableDirect"/>
/// reads every row of the table <see cref="CommandText"/> names; stored procedures do not exist.
/// </para>
/// <para>
/// Synchronous commands can be cancelled by calling <see cref="Cancel"/> from another thread.
/// Async commands also observe their cancellation token. Cancellation during a write rolls it back
/// if persistence has not started; an in-progress persistence operation is allowed to finish.
/// <see cref="CommandTimeout"/> is enforced when it is greater than zero.
/// </para>
/// </remarks>
public sealed class NetDbCommand : DbCommand
{
    private string _commandText = string.Empty;
    private CommandType _commandType = CommandType.Text;
    private readonly object _executionGate = new();
    private CancellationTokenSource? _activeExecution;
    private int _commandTimeout = 30;

    /// <summary>
    /// Makes a command with no text and no connection.
    /// </summary>
    public NetDbCommand()
    {
    }

    /// <summary>
    /// Makes a command.
    /// </summary>
    /// <param name="commandText">The SQL script.</param>
    /// <param name="connection">The connection to run it on, or null.</param>
    public NetDbCommand(string? commandText, NetDbConnection? connection = null)
    {
        CommandText = commandText;
        Connection = connection;
    }

    /// <summary>
    /// The SQL script, or for <see cref="CommandType.TableDirect"/> the table's name.
    /// </summary>
    [AllowNull]
    public override string CommandText
    {
        get => _commandText;
        set => _commandText = value ?? "";
    }

    /// <summary>
    /// Seconds before a command is cancelled; zero means no timeout. The default is 30 seconds.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is negative.</exception>
    public override int CommandTimeout
    {
        get => _commandTimeout;
        set => _commandTimeout = value >= 0 ? value : throw new ArgumentOutOfRangeException(nameof(value));
    }

    /// <summary>
    /// How <see cref="CommandText"/> is read: <see cref="CommandType.Text"/> (the default) or
    /// <see cref="CommandType.TableDirect"/>.
    /// </summary>
    /// <exception cref="NotSupportedException">
    /// It is set to <see cref="CommandType.StoredProcedure"/>.
    /// </exception>
    public override CommandType CommandType
    {
        get => _commandType;
        set => _commandType = value is CommandType.Text or CommandType.TableDirect
            ? value
            : throw new NotSupportedException($"CommandType.{value} is not supported; NetDb has no stored procedures.");
    }

    /// <summary>
    /// The connection the command runs on.
    /// </summary>
    public new NetDbConnection? Connection
    {
        get; set;
    }

    /// <summary>
    /// The command's parameters.
    /// </summary>
    public new NetDbParameterCollection Parameters { get; } = new();

    /// <inheritdoc/>
    public override bool DesignTimeVisible
    {
        get; set;
    }

    /// <inheritdoc/>
    public override UpdateRowSource UpdatedRowSource { get; set; } = UpdateRowSource.None;

    /// <inheritdoc/>
    protected override DbConnection? DbConnection
    {
        get => Connection;
        set => Connection = value switch
        {
            null => null,
            NetDbConnection connection => connection,
            _ => throw new ArgumentException($"A NetDbCommand runs on a NetDbConnection, not a {value.GetType().Name}.", nameof(value)),
        };
    }

    /// <inheritdoc/>
    protected override DbParameterCollection DbParameterCollection => Parameters;

    /// <summary>
    /// Always null: transactions spanning several commands are not supported.
    /// </summary>
    /// <exception cref="NotSupportedException">
    /// It is set to a transaction.
    /// </exception>
    protected override DbTransaction? DbTransaction
    {
        get => null;
        set
        {
            if (value is not null)
            {
                throw new NotSupportedException("NetDb does not support transactions across commands yet.");
            }
        }
    }

    /// <summary>
    /// Requests cancellation of the command currently executing on this instance.
    /// </summary>
    public override void Cancel()
    {
        lock (_executionGate)
        {
            _activeExecution?.Cancel();
        }
    }

    /// <summary>
    /// Checks the script's syntax, so errors surface before the command runs.
    /// </summary>
    /// <exception cref="FormatException">
    /// The script is malformed; the message starts with the line.
    /// </exception>
    public override void Prepare() => Script();

    /// <summary>
    /// Makes a parameter for this command; add it to <see cref="Parameters"/> to use it.
    /// </summary>
    /// <returns>
    /// The parameter.
    /// </returns>
    public new NetDbParameter CreateParameter() => new();

    /// <summary>
    /// Runs the script.
    /// </summary>
    /// <returns>
    /// The number of rows it inserted, updated and deleted; -1 when it only read.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The connection is not open, there is no script, a statement cannot be carried out, or a
    /// parameter's value does not convert to its <see cref="DbType"/>.
    /// </exception>
    /// <exception cref="FormatException">
    /// The script is malformed or uses something unsupported.
    /// </exception>
    /// <exception cref="NotSupportedException">
    /// A parameter is not an input parameter.
    /// </exception>
    public override int ExecuteNonQuery() => ExecuteWithCancellation(token => Run(cancellationToken: token).Affected, CancellationToken.None);

    /// <inheritdoc/>
    public override Task<int> ExecuteNonQueryAsync(CancellationToken cancellationToken) =>
        ExecuteAsyncWithCancellation(token => Run(cancellationToken: token).Affected, cancellationToken);

    /// <summary>
    /// Runs the script and returns the first value of the first result set.
    /// </summary>
    /// <returns>
    /// The first column of the first row; <see cref="DBNull.Value"/> when that is NULL; null when
    /// the script returned no rows.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// As for <see cref="ExecuteNonQuery"/>.
    /// </exception>
    /// <exception cref="FormatException">
    /// As for <see cref="ExecuteNonQuery"/>.
    /// </exception>
    public override object? ExecuteScalar() => ExecuteWithCancellation(token =>
        Run(cancellationToken: token).Results is [{ Rows.Count: > 0, Columns.Count: > 0 } first, ..] ? first.Rows[0][0] : null,
        CancellationToken.None);

    /// <inheritdoc/>
    public override Task<object?> ExecuteScalarAsync(CancellationToken cancellationToken) =>
        ExecuteAsyncWithCancellation(token =>
            Run(cancellationToken: token).Results is [{ Rows.Count: > 0, Columns.Count: > 0 } first, ..] ? first.Rows[0][0] : null,
            cancellationToken);

    /// <summary>
    /// Runs the script and reads the rows it returns.
    /// </summary>
    /// <returns>
    /// The reader, at the first result set.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// As for <see cref="ExecuteNonQuery"/>.
    /// </exception>
    /// <exception cref="FormatException">
    /// As for <see cref="ExecuteNonQuery"/>.
    /// </exception>
    public new NetDbDataReader ExecuteReader() => ExecuteReader(CommandBehavior.Default);

    /// <summary>
    /// Runs the script and reads the rows it returns, as <paramref name="behavior"/> asks.
    /// </summary>
    /// <remarks>
    /// <see cref="CommandBehavior.SingleResult"/> keeps the first result set and
    /// <see cref="CommandBehavior.SingleRow"/> its first row; <see cref="CommandBehavior.SchemaOnly"/>
    /// keeps the columns but no rows, and is allowed only for scripts that only read, since the
    /// script still runs. <see cref="CommandBehavior.CloseConnection"/> closes the connection with
    /// the reader. Other flags change nothing.
    /// </remarks>
    /// <param name="behavior">The behavior.</param>
    /// <returns>
    /// The reader, at the first result set.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// As for <see cref="ExecuteNonQuery"/>.
    /// </exception>
    /// <exception cref="FormatException">
    /// As for <see cref="ExecuteNonQuery"/>.
    /// </exception>
    /// <exception cref="NotSupportedException">
    /// <see cref="CommandBehavior.SchemaOnly"/> is asked of a script that changes the database.
    /// </exception>
    public new NetDbDataReader ExecuteReader(CommandBehavior behavior) =>
        ExecuteWithCancellation(token => ExecuteReaderCore(behavior, token), CancellationToken.None);

    /// <summary>
    /// Execute the command and return a <see cref="NetDbDataReader"/> with the results, as <paramref name="behavior"/> asks.
    /// </summary>
    /// <param name="behavior"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    public new async Task<NetDbDataReader> ExecuteReaderAsync(CommandBehavior behavior, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        bool schemaOnly = behavior.HasFlag(CommandBehavior.SchemaOnly);
        (List<DataTable> results, int affected) = Run(readOnlyRequired: schemaOnly, cancellationToken);
        if (behavior.HasFlag(CommandBehavior.SingleResult) || behavior.HasFlag(CommandBehavior.SingleRow))
        {
            results = results.Take(1).ToList();
        }

        foreach (DataTable result in results)
        {
            if (schemaOnly)
            {
                result.Rows.Clear();
            }
            else if (behavior.HasFlag(CommandBehavior.SingleRow))
            {
                while (result.Rows.Count > 1)
                {
                    result.Rows.RemoveAt(result.Rows.Count - 1);
                }
            }
        }

        return new NetDbDataReader(results, affected, behavior.HasFlag(CommandBehavior.CloseConnection) ? Connection : null);

    }
    /// <inheritdoc/>
    protected override Task<DbDataReader> ExecuteDbDataReaderAsync(CommandBehavior behavior, CancellationToken cancellationToken) =>
        ExecuteAsyncWithCancellation<DbDataReader>(token => ExecuteReaderCore(behavior, token), cancellationToken);

    private NetDbDataReader ExecuteReaderCore(CommandBehavior behavior, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        bool schemaOnly = behavior.HasFlag(CommandBehavior.SchemaOnly);
        (List<DataTable> results, int affected) = Run(readOnlyRequired: schemaOnly, cancellationToken);
        if (behavior.HasFlag(CommandBehavior.SingleResult) || behavior.HasFlag(CommandBehavior.SingleRow))
        {
            results = results.Take(1).ToList();
        }

        foreach (DataTable result in results)
        {
            if (schemaOnly)
            {
                result.Rows.Clear();
            }
            else if (behavior.HasFlag(CommandBehavior.SingleRow))
            {
                while (result.Rows.Count > 1)
                {
                    result.Rows.RemoveAt(result.Rows.Count - 1);
                }
            }
        }

        return new NetDbDataReader(results, affected, behavior.HasFlag(CommandBehavior.CloseConnection) ? Connection : null);
    }

    /// <inheritdoc/>
    protected override DbParameter CreateDbParameter() => CreateParameter();

    /// <inheritdoc/>
    protected override DbDataReader ExecuteDbDataReader(CommandBehavior behavior) => ExecuteReader(behavior);

    /// <summary>
    /// Runs the script on the connection's database.
    /// </summary>
    /// <param name="readOnlyRequired">True to refuse a script that changes the database.</param>
    /// <param name="cancellationToken">Cancels parsing or execution before persistence begins.</param>
    /// <returns>
    /// The result sets, in order, and the rows inserted, updated and deleted; -1 when the script only read.
    /// </returns>
    private (List<DataTable> Results, int Affected) Run(bool readOnlyRequired = false, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Database database = (Connection ?? throw new InvalidOperationException("The command has no connection.")).RequireOpen();
        List<SqlStatement> script = _commandType == CommandType.TableDirect
            ? Script()
            : ScriptParser.Parse(_commandText, cancellationToken);
        bool readOnly = script.All(statement => statement.IsReadOnly);
        if (readOnlyRequired && !readOnly)
        {
            throw new NotSupportedException("CommandBehavior.SchemaOnly is allowed only for scripts that only read, since the script still runs.");
        }

        cancellationToken.ThrowIfCancellationRequested();
        (List<DataTable> results, int affected) = database.Run(script, Values(), cancellationToken);
        return (results, readOnly ? -1 : affected);
    }

    private T ExecuteWithCancellation<T>(Func<CancellationToken, T> operation, CancellationToken externalToken) =>
        ExecuteStarted(StartExecution(externalToken), operation);

    private Task<T> ExecuteAsyncWithCancellation<T>(Func<CancellationToken, T> operation, CancellationToken externalToken)
    {
        ExecutionCancellation execution = StartExecution(externalToken);
        return Task.Run(() => ExecuteStarted(execution, operation));
    }

    private ExecutionCancellation StartExecution(CancellationToken externalToken)
    {
        int timeoutSeconds = CommandTimeout;
        ExecutionCancellation execution = new ExecutionCancellation(externalToken, timeoutSeconds);
        lock (_executionGate)
        {
            if (_activeExecution is not null)
            {
                execution.Dispose();
                throw new InvalidOperationException("This command is already executing.");
            }
            _activeExecution = execution.TokenSource;
        }
        return execution;
    }

    private T ExecuteStarted<T>(ExecutionCancellation execution, Func<CancellationToken, T> operation)
    {
        try
        {
            execution.Token.ThrowIfCancellationRequested();
            return operation(execution.Token);
        }
        catch (OperationCanceledException ex) when (execution.TimedOut)
        {
            throw new TimeoutException($"The command exceeded its {execution.TimeoutSeconds}-second timeout.", ex);
        }
        finally
        {
            lock (_executionGate)
            {
                if (ReferenceEquals(_activeExecution, execution.TokenSource))
                {
                    _activeExecution = null;
                }
            }
            execution.Dispose();
        }
    }

    private sealed class ExecutionCancellation : IDisposable
    {
        private readonly CancellationTokenSource? _timeout;
        public CancellationTokenSource TokenSource { get; }
        public CancellationToken Token => TokenSource.Token;
        public int TimeoutSeconds { get; }
        public bool TimedOut => _timeout?.IsCancellationRequested == true;

        public ExecutionCancellation(CancellationToken externalToken, int timeoutSeconds)
        {
            TimeoutSeconds = timeoutSeconds;
            _timeout = timeoutSeconds == 0 ? null : new CancellationTokenSource();
            TokenSource = _timeout is null
                ? CancellationTokenSource.CreateLinkedTokenSource(externalToken)
                : CancellationTokenSource.CreateLinkedTokenSource(externalToken, _timeout.Token);
            _timeout?.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));
        }

        public void Dispose()
        {
            TokenSource.Dispose();
            _timeout?.Dispose();
        }
    }

    /// <summary>
    /// Parses the command's script.
    /// </summary>
    /// <returns>
    /// The statements.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// <see cref="CommandText"/> is blank.
    /// </exception>
    /// <exception cref="FormatException">
    /// The script is malformed or uses something unsupported.
    /// </exception>
    private List<SqlStatement> Script()
    {
        if (string.IsNullOrWhiteSpace(_commandText))
        {
            throw new InvalidOperationException("The command has no CommandText.");
        }

        return _commandType == CommandType.TableDirect
            ? [new SelectStatement(1) { Items = [new SelectItem(new ColumnReference(1, null, "*"), null)], Table = _commandText.Trim() }]
            : ScriptParser.Parse(_commandText);
    }

    /// <summary>
    /// Gathers the parameters' values.
    /// </summary>
    /// <returns>
    /// The values by name, as <see cref="Provident.Foundations.NetDb.Database.Execute"/> takes them.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// A parameter has no name, or its value does not convert to its <see cref="DbType"/>.
    /// </exception>
    /// <exception cref="NotSupportedException">
    /// A parameter is not an input parameter.
    /// </exception>
    private Dictionary<string, object?> Values()
    {
        Dictionary<string, object?> values = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        foreach (NetDbParameter parameter in Parameters)
        {
            if (parameter.Direction != ParameterDirection.Input)
            {
                throw new NotSupportedException($"Parameter {parameter.ParameterName} is {parameter.Direction}; NetDb has input parameters only.");
            }

            if (parameter.ParameterName.Length == 0)
            {
                throw new InvalidOperationException("Every parameter needs a name, such as @id; NetDb has no positional parameters.");
            }

            values[parameter.ParameterName] = parameter.QueryValue();
        }
        return values;
    }
}
