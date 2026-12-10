namespace Provident.Foundations.NetDb;

/// <summary>
/// Keeps a database in a file: checkpoints, backups and how carefully writes reach the disk.
/// </summary>
/// <remarks>
/// A database kept in a file survives a crash without losing a committed write. Each write that
/// changes rows appends them to a change log, <c>FileName.log</c>, before it is accepted; a write
/// that changes the schema saves the whole file instead. A checkpoint saves the whole file and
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
    string? FileName { get; }

    /// <summary>
    /// How long logged changes may wait before a checkpoint saves them; zero or less for never
    /// (they are still safe in the log). One minute unless changed. No effect in memory alone.
    /// </summary>
    TimeSpan CheckpointInterval { get; set; }

    /// <summary>
    /// The size in bytes past which the change log is checkpointed at the end of a write; 16 MiB
    /// unless changed. Zero checkpoints after every write.
    /// </summary>
    long CheckpointLogSize { get; set; }

    /// <summary>
    /// True to force each write's log record to the disk before the write returns, which survives a
    /// power failure but costs a disk flush per write; false (the default) to hand it to the
    /// operating system, which survives a crash of the process.
    /// </summary>
    bool SyncToDisk { get; set; }

    /// <summary>
    /// Saves every table to <see cref="FileName"/> and empties the change log, holding the read lock
    /// so the tables stay still.
    /// </summary>
    /// <remarks>
    /// Checkpoints also happen by themselves (see <see cref="CheckpointInterval"/>); calling this
    /// only makes the file whole sooner, since committed changes are already safe in the log.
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
    /// Works for a database in memory alone too, which is how to keep one. Holds the read lock
    /// while writing; the copy is written beside its name and moved into place.
    /// </remarks>
    /// <param name="fileName">The copy's file; it is replaced if it exists.</param>
    /// <exception cref="InvalidOperationException">
    /// This thread is inside a read or write, or <paramref name="fileName"/> is this database's own file.
    /// </exception>
    /// <exception cref="IOException">
    /// The copy could not be written.
    /// </exception>
    void Backup(string fileName);
}
