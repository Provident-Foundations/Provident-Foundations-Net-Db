namespace Provident.Foundations.NetDb;

/// <summary>
/// Keeps a database in a file: checkpoints, backups and how carefully writes reach the disk.
/// </summary>
/// <remarks>
/// A file-backed database records committed writes in a snapshot or change log for recovery after
/// a process crash. Power-loss durability also depends on <see cref="SyncToDisk"/> and the storage
/// system. Each write that changes rows appends them to <c>FileName.log</c> before it is accepted;
/// a write that changes the schema saves the whole file instead. A checkpoint saves the whole file and
/// empties the log: one runs every <see cref="CheckpointInterval"/> while there are logged changes,
/// whenever the log grows past <see cref="CheckpointLogSize"/>, when the database is disposed, and at
/// <see cref="Checkpoint"/>. Opening replays the log over the file. Files are written beside their
/// name and moved into place. A schema write commits when its snapshot is replaced; older log records
/// are retained until a checkpoint and skipped during replay. Incomplete log tails are reported by
/// <see cref="Database.DiscardedLogTailBytes"/>; checksum corruption prevents opening. Automatic
/// checkpoint failures are available through <see cref="Database.LastCheckpointException"/>.
/// The format cannot distinguish every corrupted length from an incomplete final record; examine
/// the reported discarded-byte count when recovery matters.
/// </remarks>
public interface IDurableDatabase
{
    /// <summary>
    /// The file that keeps the tables, as a full path; null for a database in memory alone.
    /// </summary>
    string? FileName
    {
        get;
    }

    /// <summary>
    /// Gets or sets the interval between automatic checkpoint attempts. A value of zero or less
    /// disables the timer. The default is one minute for file-backed databases and zero for
    /// in-memory databases.
    /// </summary>
    TimeSpan CheckpointInterval
    {
        get; set;
    }

    /// <summary>
    /// Gets or sets the log size, in bytes, above which a checkpoint is attempted after a write.
    /// The default is 16 MiB. Zero attempts a checkpoint after a write if the log is nonempty.
    /// </summary>
    long CheckpointLogSize
    {
        get; set;
    }

    /// <summary>
    /// Gets or sets whether to request a disk flush for each log write. The default is true. When
    /// <see langword="false"/>, log data is flushed to the operating system but can be lost on power failure.
    /// When <see langword="true"/>, a disk flush is requested before the write returns; its durability
    /// still depends on the operating system and storage hardware.
    /// </summary>
    bool SyncToDisk
    {
        get; set;
    }

    /// <summary>
    /// Saves every table to <see cref="FileName"/> and empties the change log, holding the exclusive
    /// database and process-wide writer locks so the tables stay still.
    /// </summary>
    /// <remarks>
    /// Checkpoints are also attempted automatically; see <see cref="CheckpointInterval"/> and
    /// <see cref="CheckpointLogSize"/>. Committed changes may already be included in the snapshot
    /// or remain in the log until a checkpoint succeeds.
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    /// The database has no file, or this thread is inside a read or write.
    /// </exception>
    /// <exception cref="IOException">
    /// The snapshot or log could not be written. If log cleanup fails after the snapshot is saved,
    /// the instance becomes unavailable and must be disposed and reopened.
    /// </exception>
    void Checkpoint();

    /// <summary>
    /// Saves a copy of every table to another file, which can be opened as a database.
    /// </summary>
    /// <remarks>
    /// Works for a database in memory alone too, which is how to keep one. Holds a stable local read
    /// view while writing; the target's change log is locked to prevent replacing a database open elsewhere.
    /// </remarks>
    /// <param name="fileName">The copy's file; it is replaced if it exists.</param>
    /// <exception cref="InvalidOperationException">
    /// This thread is inside a read or write, or <paramref name="fileName"/> is this database's own file.
    /// </exception>
    /// <exception cref="IOException">
    /// The copy could not be written, or the target is currently open as a database.
    /// </exception>
    void Backup(string fileName);
}
