using System.Data;
using Provident.Foundations.NetDb.Evaluation;
using Provident.Foundations.NetDb.Execution;
using Provident.Foundations.NetDb.Schema;
using Provident.Foundations.NetDb.Storage;
using Provident.Foundations.NetDb.Syntax;
using Provident.Foundations.NetDb.Transactions;

namespace Provident.Foundations.NetDb;

/// <summary>
/// A thread-safe in-memory database: tables that SQL scripts or the schema methods here create,
/// change and drop; whose rows SQL reads (<see cref="Query"/>, <see cref="Scalar"/>) and changes
/// (<see cref="Execute"/>), or code reads and changes inside <see cref="Read{T}"/> and
/// <see cref="Write{T}"/>; and that a file keeps, when the database is opened with one.
/// </summary>
/// <remarks>
/// <para>
/// The database is a front for parts that each do one thing: <see cref="ScriptParser"/> turns SQL
/// into syntax trees; a <see cref="ScriptRunner"/> carries them out; a <see cref="SchemaEditor"/>
/// changes the schema; a <see cref="DatabaseLock"/>, <see cref="ChangeTracker"/> and
/// <see cref="WriteCoordinator"/> coordinate reads, writes and recovery; and an
/// <see cref="IDatabaseStore"/> keeps the tables, in memory alone or in a file.
/// </para>
/// <para>
/// Threads. Many threads may read at once; one writes at a time, and nobody reads while it does.
/// Reading means <see cref="Read{T}"/>, <see cref="Checkpoint"/>, the informational members, and
/// <see cref="Query"/> and <see cref="Scalar"/> of scripts made only of SELECTs; writing means
/// <see cref="Write{T}"/>, <see cref="Execute"/>, any other query, <see cref="Clear"/> and every
/// schema method. See <see cref="ITransactionalDatabase"/>.
/// </para>
/// <para>
/// Files. A database opened with <see cref="Database(string)"/> persists its tables in that file
/// and a change log; see <see cref="IDurableDatabase"/> for recovery and durability guarantees.
/// The change log is held open for this database alone, so no other database, in this process or
/// another, can open the same file meanwhile. After reopening, identity columns continue after the
/// largest value present.
/// </para>
/// </remarks>
public sealed class Database : ISqlDatabase, ITransactionalDatabase, IDatabaseSchema, IDurableDatabase, IDisposable, IAsyncDisposable
{
    private readonly DatabaseLock gate = new();
    private readonly IDatabaseStore store;
    private readonly Catalog catalog;
    private readonly SchemaEditor schema;
    private readonly WriteCoordinator writes;
    private readonly CheckpointScheduler scheduler;
    private Exception? lastCheckpointException;
    private int disposed;

    /// <summary>
    /// Lets one checkpoint or backup at a time write files under the read lock. Taken before the
    /// read lock, never while holding either lock.
    /// </summary>
    private readonly Lock fileGate = new();

    /// <summary>
    /// Initializes a new, empty database that lives in memory alone.
    /// </summary>
    public Database()
        : this(new MemoryStore())
    {
    }

    /// <summary>
    /// Initializes a new database from a file, or creates an empty database for that file.
    /// </summary>
    /// <remarks>
    /// The file is read and its change log replayed before the constructor returns. Opening creates
    /// the log if necessary and may remove an incomplete log tail. Checkpoints run every minute
    /// while there are changes; see <see cref="CheckpointInterval"/>.
    /// </remarks>
    /// <param name="fileName">The file. Its change log is the same name plus <c>.log</c>.</param>
    /// <exception cref="IOException">
    /// Another database has the file open, in this process or another, or it cannot be opened.
    /// </exception>
    /// <exception cref="InvalidDataException">
    /// The file or its log is damaged, or is not a Provident Foundations NetDb file.
    /// </exception>
    public Database(string fileName)
        : this(new FileDatabaseStore(fileName)) =>
        CheckpointInterval = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Opens the database a store keeps, which then belongs to the database.
    /// </summary>
    /// <param name="store">The store; it is disposed if loading fails.</param>
    /// <exception cref="InvalidDataException">
    /// What the store keeps is damaged.
    /// </exception>
    internal Database(IDatabaseStore store)
    {
        this.store = store;
        try
        {
            catalog = new Catalog(store.Load());
            ChangeTracker tracker = new ChangeTracker(gate);
            foreach (DataTable table in catalog.Tables)
            {
                tracker.Watch(table);
            }

            schema = new SchemaEditor(catalog, tracker);
            writes = new WriteCoordinator(gate, tracker, catalog, store, RecordCheckpointFailure);
            scheduler = new CheckpointScheduler(CheckpointIfDirty);
        }
        catch
        {
            store.Dispose();
            throw;
        }
    }

    /// <summary>
    /// Gets a short name value for display purposes.
    /// </summary>
    public string? Name
    {
        get
        {
            if (store.FileName is null)
            {
                return null;
            }
            return Path.GetFileNameWithoutExtension(store.FileName);
        }
    }

    /// <inheritdoc/>
    public string? FileName => store.FileName;

    /// <summary>
    /// Gets the number of incomplete trailing log bytes removed when the database was opened.
    /// </summary>
    public long DiscardedLogTailBytes => store is FileDatabaseStore fileStore ? fileStore.DiscardedTailBytes : 0;

    /// <summary>
    /// Gets the most recent checkpoint failure, including failures from automatic checkpoints.
    /// The value remains available after a later successful checkpoint.
    /// </summary>
    public Exception? LastCheckpointException => Volatile.Read(ref lastCheckpointException);

    /// <inheritdoc/>
    public TimeSpan CheckpointInterval
    {
        get => scheduler.Interval;
        set => scheduler.Interval = value;
    }

    /// <inheritdoc/>
    public long CheckpointLogSize
    {
        get => writes.CheckpointLogSize;
        set => writes.CheckpointLogSize = value;
    }

    /// <inheritdoc/>
    public bool SyncToDisk
    {
        get => store.SyncToDisk;
        set => store.SyncToDisk = value;
    }

    /// <inheritdoc/>
    public int Count => Read(() => schema.Count);

    /// <inheritdoc/>
    public IReadOnlyList<string> TableNames => Read(() => schema.TableNames);

    /// <inheritdoc/>
    public T Read<T>(Func<T> body) => gate.Read(body);

    /// <inheritdoc/>
    public void Read(Action body) => gate.Read(() =>
    {
        body();
        return true;
    });

    /// <inheritdoc/>
    public T Write<T>(Func<T> body) => writes.Write(body);

    /// <inheritdoc/>
    public Task<T> WriteAsync<T>(Func<CancellationToken, T> body, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(body);
        return Task.Run(() => writes.Write(() => body(cancellationToken), cancellationToken), cancellationToken);
    }

    /// <inheritdoc/>
    public void Write(Action body) => writes.Write(() =>
    {
        body();
        return true;
    });

    /// <inheritdoc/>
    public DataTable Table(string name)
    {
        if (!gate.HoldsAny)
        {
            throw new InvalidOperationException("Tables can be used only inside Database.Read or Database.Write.");
        }

        return catalog.Get(name);
    }

    /// <summary>
    /// Returns a detached copy of a table and its current rows.
    /// </summary>
    /// <remarks>
    /// Table, row and column changes on the copy do not update the database. Reference-type cell
    /// values and extended property values can be shared with the live table; callers must not mutate
    /// those objects in place.
    /// </remarks>
    /// <param name="name">The name of the table, compared without regard to case.</param>
    /// <returns>A detached copy of the table.</returns>
    /// <exception cref="InvalidOperationException">The table does not exist.</exception>
    public DataTable GetTableSnapshot(string name) => Read(() => catalog.Get(name).Copy());

    /// <inheritdoc/>
    public void Checkpoint()
    {
        if (store.FileName is null)
        {
            throw new InvalidOperationException("This database lives in memory alone; open it with a file name to checkpoint it.");
        }

        gate.RequireNone(nameof(Checkpoint));
        lock (fileGate)
        {
            try
            {
                Read(() =>
                {
                    try
                    {
                        store.Save(catalog.Set);
                    }
                    catch (StorageStateException failure)
                    {
                        gate.MarkUnavailable(failure);
                        throw;
                    }
                });
            }
            catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
            {
                RecordCheckpointFailure(failure);
                throw;
            }
        }
    }

    /// <summary>
    /// Saves the database to its file on a thread-pool thread; see <see cref="Checkpoint"/>.
    /// </summary>
    /// <param name="cancellationToken">Cancels the call only if it has not started.</param>
    public Task CheckpointAsync(CancellationToken cancellationToken = default)
    {
        gate.RequireNone(nameof(CheckpointAsync));
        return Task.Run(Checkpoint, cancellationToken);
    }

    /// <summary>
    /// Writes a backup of the database on a thread-pool thread; see <see cref="Backup"/>.
    /// </summary>
    /// <param name="fileName">The backup file.</param>
    /// <param name="cancellationToken">Cancels the call only if it has not started.</param>
    public Task BackupAsync(string fileName, CancellationToken cancellationToken = default)
    {
        gate.RequireNone(nameof(BackupAsync));
        return Task.Run(() => Backup(fileName), cancellationToken);
    }

    /// <inheritdoc/>
    public void Backup(string fileName)
    {
        string path = Path.GetFullPath(fileName);

        // Windows and macOS file systems are case-insensitive by default, so a case variant names the same file.
        StringComparison comparison = OperatingSystem.IsWindows() || OperatingSystem.IsMacOS()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;
        if (string.Equals(path, FileName, comparison))
        {
            throw new InvalidOperationException("A backup cannot replace the database's own file; use Checkpoint.");
        }

        gate.RequireNone(nameof(Backup));
        lock (fileGate)
        {
            Read(() => SnapshotFile.Write(path, catalog.Set.Tables, 0));
        }
    }

    /// <inheritdoc/>
    public void Clear() => Write(schema.Clear);

    /// <inheritdoc/>
    public void Add(DataTable table) => Write(() => schema.Add(table));

    /// <inheritdoc/>
    public int Execute(string sql, object? parameters = null)
    {
        List<SqlStatement> script = ScriptParser.Parse(sql);
        Dictionary<string, object?> values = ParameterValues.From(parameters);
        return Write(() => Runner(values).Run(script).Affected);
    }

    /// <summary>
    /// Parses and runs a script on a worker thread, observing cancellation while parsing and executing.
    /// A canceled write is rolled back unless persistence has already started.
    /// </summary>
    /// <param name="sql">The script.</param>
    /// <param name="parameters">The parameter values.</param>
    /// <param name="cancellationToken">Cancels parsing or execution before persistence begins.</param>
    /// <returns>The number of inserted, updated and deleted rows.</returns>
    public async Task<int> ExecuteAsync(string sql, object? parameters = null, CancellationToken cancellationToken = default)
    {
        List<SqlStatement> script = await ScriptParser.ParseAsync(sql, cancellationToken).ConfigureAwait(false);
        return await Task.Run(() => Run(script, parameters, cancellationToken).Affected, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public DataTable Query(string sql, object? parameters = null) =>
        Run(ScriptParser.Parse(sql), parameters).Results.LastOrDefault() ?? new DataTable("Result");

    /// <summary>
    /// Runs a script and returns the rows of its last result, parsing and running off the calling thread.
    /// </summary>
    /// <param name="sql">The script.</param>
    /// <param name="parameters">The parameter values.</param>
    /// <param name="cancellationToken">Cancels parsing, waiting for the database lock, or execution.</param>
    public async Task<DataTable> QueryAsync(string sql, object? parameters = null, CancellationToken cancellationToken = default)
    {
        List<SqlStatement> script = await ScriptParser.ParseAsync(sql, cancellationToken).ConfigureAwait(false);
        (List<DataTable> results, _) = await Task.Run(() => Run(script, parameters, cancellationToken), cancellationToken).ConfigureAwait(false);
        return results.LastOrDefault() ?? new DataTable("Result");
    }

    /// <summary>
    /// Runs a script and returns the first value of its last result, or null; see <see cref="QueryAsync"/>.
    /// </summary>
    /// <param name="sql">The script.</param>
    /// <param name="parameters">The parameter values.</param>
    /// <param name="cancellationToken">Cancels parsing, waiting for the database lock, or execution.</param>
    public async Task<object?> ScalarAsync(string sql, object? parameters = null, CancellationToken cancellationToken = default) =>
        await QueryAsync(sql, parameters, cancellationToken).ConfigureAwait(false) is { Rows.Count: > 0, Columns.Count: > 0 } result
            ? SqlValues.Value(result.Rows[0][0])
            : null;

    /// <inheritdoc/>
    public object? Scalar(string sql, object? parameters = null) =>
        Query(sql, parameters) is { Rows.Count: > 0, Columns.Count: > 0 } result ? SqlValues.Value(result.Rows[0][0]) : null;

    /// <inheritdoc/>
    public void DropTable(string table, bool cascade = false) => Write(() => schema.DropTable(table, cascade));

    /// <inheritdoc/>
    public void RenameTable(string table, string newName) => Write(() => schema.RenameTable(table, newName));

    /// <inheritdoc/>
    public DataColumn AddColumn(string table, DataColumn column) => Write(() => schema.AddColumn(table, column));

    /// <inheritdoc/>
    public void DropColumn(string table, string column) => Write(() => schema.DropColumn(table, column));

    /// <inheritdoc/>
    public void RenameColumn(string table, string column, string newName) => Write(() => schema.RenameColumn(table, column, newName));

    /// <inheritdoc/>
    public void ChangeColumnType(string table, string column, Type type, int maxLength = -1) =>
        Write(() => schema.ChangeColumnType(table, column, type, maxLength));

    /// <inheritdoc/>
    public void SetColumnNullable(string table, string column, bool allowNull) =>
        Write(() => schema.SetColumnNullable(table, column, allowNull));

    /// <inheritdoc/>
    public void SetColumnDefault(string table, string column, object? value) => Write(() => schema.SetColumnDefault(table, column, value));

    /// <inheritdoc/>
    public UniqueConstraint SetPrimaryKey(string table, string? name, params string[] columns) =>
        Write(() => schema.SetPrimaryKey(table, name, columns));

    /// <inheritdoc/>
    public UniqueConstraint AddUnique(string table, string? name, params string[] columns) => Write(() => schema.AddUnique(table, name, columns));

    /// <inheritdoc/>
    public ForeignKeyConstraint AddForeignKey(string? name, string childTable, string[] childColumns, string parentTable,
        string[]? parentColumns = null, Rule deleteRule = Rule.None, Rule updateRule = Rule.None) =>
        Write(() => schema.AddForeignKey(name, childTable, childColumns, parentTable, parentColumns, deleteRule, updateRule));

    /// <inheritdoc/>
    public void DropConstraint(string table, string name) => Write(() => schema.DropConstraint(table, name));

    /// <inheritdoc/>
    public void CreateIndex(string? name, string table, bool unique, params string[] columns) =>
        Write(() => schema.CreateIndex(name, table, unique, columns));

    /// <inheritdoc/>
    public void DropIndex(string name, string? table = null) => Write(() => schema.DropIndex(name, table));

    /// <inheritdoc/>
    public IReadOnlyList<(string Name, string[] Columns)> GetIndexes(string table) => Read(() => schema.GetIndexes(table));

    /// <inheritdoc/>
    public string? GetDescription(string table, string? column = null) => Read(() => schema.GetDescription(table, column));

    /// <inheritdoc/>
    public void SetDescription(string table, string? column, string? text) => Write(() => schema.SetDescription(table, column, text));

    /// <summary>
    /// Closes the database: saves any logged changes, if it has a file, and releases the file.
    /// No other thread may still be using it. A final checkpoint failure is propagated after the
    /// store and lock are released. An unavailable instance is closed without a final checkpoint.
    /// </summary>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref disposed, 1) != 0)
        {
            return;
        }

        scheduler.Dispose();
        try
        {
            if (!gate.IsUnavailable && store.IsDirty)
            {
                Checkpoint();
            }
        }
        finally
        {
            try
            {
                store.Dispose();
            }
            finally
            {
                gate.Dispose();
            }
        }
    }

    /// <summary>
    /// Closes the database as <see cref="Dispose"/> does, running the final checkpoint off the calling thread.
    /// </summary>
    public ValueTask DisposeAsync() => new(Task.Run(Dispose));

    /// <summary>
    /// Closes the files without a final checkpoint, as a crash would, leaving changes in the log.
    /// For tests.
    /// </summary>
    internal void Abandon()
    {
        scheduler.Dispose();
        store.Dispose();
        gate.Dispose();
    }

    /// <summary>
    /// Runs a parsed script: under the read lock when it only reads, otherwise as one write.
    /// </summary>
    /// <param name="script">The statements.</param>
    /// <param name="parameters">The parameters' values, as for <see cref="Execute"/>.</param>
    /// <param name="cancellationToken">Cancels the operation while waiting for a lock or running the script.</param>
    /// <returns>
    /// The rows of each statement that returned any, in order, and the number of rows inserted,
    /// updated and deleted.
    /// </returns>
    /// <exception cref="FormatException">
    /// A statement uses something unsupported; the message starts with its line.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// A statement cannot be carried out; the message starts with its line.
    /// </exception>
    internal (List<DataTable> Results, int Affected) Run(IReadOnlyList<SqlStatement> script, object? parameters,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Dictionary<string, object?> values = ParameterValues.From(parameters);
        return script.All(statement => statement.IsReadOnly)
            ? gate.Read(() => Runner(values, cancellationToken).Run(script), cancellationToken)
            : writes.Write(() => Runner(values, cancellationToken).Run(script), cancellationToken);
    }

    /// <summary>
    /// Makes the runner of one script, against this database.
    /// </summary>
    /// <param name="parameters">The script's parameter values.</param>
    /// <param name="cancellationToken">Cancels the script.</param>
    /// <returns>The runner.</returns>
    private ScriptRunner Runner(IReadOnlyDictionary<string, object?> parameters, CancellationToken cancellationToken = default) =>
        new(catalog, schema, parameters, cancellationToken);

    /// <summary>
    /// Runs a checkpoint if the log holds changes, keeping them there if it fails; for the timer and <see cref="Dispose"/>.
    /// </summary>
    private void CheckpointIfDirty()
    {
        try
        {
            if (!gate.IsUnavailable && store.IsDirty)
            {
                Checkpoint();
            }
        }
        catch (Exception failure)
        {
            RecordCheckpointFailure(failure);
        }
    }

    private void RecordCheckpointFailure(Exception failure) => Volatile.Write(ref lastCheckpointException, failure);
}
