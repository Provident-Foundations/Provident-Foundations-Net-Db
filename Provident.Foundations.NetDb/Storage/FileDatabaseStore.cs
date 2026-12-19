using System.Data;

namespace Provident.Foundations.NetDb.Storage;

/// <summary>
/// Keeps a database in a file, with a change log beside it that makes each write durable without
/// saving the whole file.
/// </summary>
/// <remarks>
/// A write that changes rows appends them to the log, <c>FileName.log</c>; a write that changes the
/// schema saves the whole file instead. A checkpoint (<see cref="Save"/>) saves the whole file and
/// empties the log. Loading replays the log over the file. The log is held open for this store
/// alone, so no other database, in this process or another, can open the same file meanwhile.
/// </remarks>
internal sealed class FileDatabaseStore : IDatabaseStore
{
    private readonly ChangeLog _log;

    /// <summary>
    /// True while a checkpoint is needed; read by the checkpoint timer.
    /// </summary>
    private volatile bool _dirty;

    /// <summary>
    /// Opens the change log of a file, for this store alone.
    /// </summary>
    /// <param name="fileName">The file. Its change log is the same name plus <c>.log</c>.</param>
    /// <exception cref="IOException">
    /// Another database has the file open, in this process or another, or it cannot be opened.
    /// </exception>
    public FileDatabaseStore(string fileName)
    {
        FileName = Path.GetFullPath(fileName);
        try
        {
            _log = new ChangeLog(FileName + ".log");
        }
        catch (IOException e)
        {
            throw new IOException($"'{FileName}' is open in another database, or cannot be opened: {e.Message}", e);
        }
    }

    internal FileDatabaseStore(string fileName, ChangeLog log)
    {
        FileName = Path.GetFullPath(fileName);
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
    }

    /// <summary>
    /// Closes the log, which lets others open the file. Saves nothing.
    /// </summary>
    public void Dispose() => _log.Dispose();
}
