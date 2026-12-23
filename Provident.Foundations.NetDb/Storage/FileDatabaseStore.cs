using System.Data;

namespace Provident.Foundations.NetDb.Storage;

/// <summary>
/// Keeps a database in a file, with a change log beside it that makes each write durable without
/// saving the whole file.
/// </summary>
/// <remarks>
/// A write that changes rows appends them to the log, <c>FileName.log</c>; a write that changes the
/// schema saves the whole file instead. A checkpoint (<see cref="Save"/>) saves the whole file and
/// empties the log. Loading replays the log over the file. Multiple processes may open the files;
/// a process-wide mutex serializes writes and checkpoint operations.
/// </remarks>
internal sealed class FileDatabaseStore : IDatabaseStore
{
    private readonly ChangeLog _log;
    private readonly InterProcessWriterLock _writerLock;
    private long _observedLogLength;
    private long _observedLogWriteTicks;
    private long _observedSnapshotLength;
    private long _observedSnapshotWriteTicks;

    /// <summary>
    /// True while a checkpoint is needed; read by the checkpoint timer.
    /// </summary>
    private volatile bool _dirty;

    /// <summary>
    /// Opens the change log for a database file, shared with other processes.
    /// </summary>
    /// <param name="fileName">The file. Its change log is the same name plus <c>.log</c>.</param>
    /// <exception cref="IOException">
    /// The file or change log cannot be opened.
    /// </exception>
    public FileDatabaseStore(string fileName)
    {
        FileName = Path.GetFullPath(fileName);
        _writerLock = new InterProcessWriterLock(FileName);
        try
        {
            _log = new ChangeLog(FileName + ".log");
        }
        catch (IOException e)
        {
            _writerLock.Dispose();
            throw new IOException($"'{FileName}' cannot be opened: {e.Message}", e);
        }
    }

    internal FileDatabaseStore(string fileName, ChangeLog log)
    {
        FileName = Path.GetFullPath(fileName);
        _writerLock = new InterProcessWriterLock(FileName);
        this._log = log;
    }

    /// <inheritdoc/>
    public string FileName
    {
        get;
    }

    /// <inheritdoc/>
    public bool SyncToDisk
    {
        get => _log.SyncToDisk;
        set => _log.SyncToDisk = value;
    }

    /// <inheritdoc/>
    public bool IsDirty => _dirty;

    /// <inheritdoc/>
    public long LogLength => _log.Length;

    /// <inheritdoc/>
    public bool HasExternalChanges
    {
        get
        {
            (long length, long writeTicks) = SnapshotSignature();
            long logWriteTicks = File.GetLastWriteTimeUtc(FileName + ".log").Ticks;
            return _log.Length != _observedLogLength
                || logWriteTicks != _observedLogWriteTicks
                || length != _observedSnapshotLength
                || writeTicks != _observedSnapshotWriteTicks;
        }
    }

    /// <inheritdoc/>
    public IDisposable AcquireWriteLock(CancellationToken cancellationToken = default) => _writerLock.Acquire(cancellationToken);

    /// <summary>
    /// The number of incomplete log bytes removed while opening the database.
    /// </summary>
    public long DiscardedTailBytes => _log.DiscardedTailBytes;

    /// <inheritdoc/>
    /// <remarks>
    /// Reads the file, if there is one, and replays the log over it, discarding an incomplete tail.
    /// </remarks>
    /// <exception cref="InvalidDataException">
    /// The file or its log is damaged, is not a Provident Foundations NetDb file, or the log breaks a constraint.
    /// </exception>
    public DataSet Load()
    {
        (DataSet set, long sequence) = File.Exists(FileName) ? SnapshotFile.Read(FileName) : (new DataSet(), 0);
        set.EnforceConstraints = false;
        _log.Replay(set, sequence);
        try
        {
            set.EnforceConstraints = true;
        }
        catch (ConstraintException e)
        {
            throw new InvalidDataException($"The change log of '{FileName}' breaks a constraint: {e.Message}", e);
        }
        _dirty = _log.Sequence > sequence;
        ObserveFiles();
        return set;
    }

    /// <inheritdoc/>
    public void Persist(DataSet set, bool schemaChanged, IEnumerable<DataRow> changedRows)
    {
        if (schemaChanged)
        {
            bool logHasRecords = _log.Length > 0;
            SnapshotFile.Write(FileName, set.Tables, _log.Sequence);
            _dirty = logHasRecords;
            ObserveFiles();
            return;
        }
        List<DataRow> rows = changedRows
            .Where(row => row.RowState is DataRowState.Added or DataRowState.Modified or DataRowState.Deleted)
            .ToList();
        if (rows.Count == 0)
        {
            return;
        }

        _log.Append(rows);
        _dirty = true;
        ObserveFiles();
    }

    /// <inheritdoc/>
    public void Save(DataSet set)
    {
        SnapshotFile.Write(FileName, set.Tables, _log.Sequence);
        try
        {
            _log.Reset();
        }
        catch (Exception e)
        {
            throw new StorageStateException("The snapshot was saved, but log cleanup failed; reopen the database before further use.", e);
        }
        _dirty = false;
        ObserveFiles();
    }

    private (long Length, long WriteTicks) SnapshotSignature()
    {
        if (!File.Exists(FileName))
        {
            return (0, 0);
        }

        FileInfo file = new FileInfo(FileName);
        return (file.Length, file.LastWriteTimeUtc.Ticks);
    }

    private void ObserveFiles()
    {
        _observedLogLength = _log.Length;
        _observedLogWriteTicks = File.GetLastWriteTimeUtc(FileName + ".log").Ticks;
        (_observedSnapshotLength, _observedSnapshotWriteTicks) = SnapshotSignature();
    }

    /// <summary>
    /// Closes the log and releases the writer mutex handle. Saves nothing.
    /// </summary>
    public void Dispose()
    {
        try
        {
            _log.Dispose();
        }
        finally
        {
            _writerLock.Dispose();
        }
    }
}
