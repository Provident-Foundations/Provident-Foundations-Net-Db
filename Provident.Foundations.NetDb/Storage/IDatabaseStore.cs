using System.Data;

namespace Provident.Foundations.NetDb.Storage;

/// <summary>
/// Where a database's tables are kept between runs, and how each write is made durable.
/// </summary>
/// <remarks>
/// The database calls <see cref="Persist"/> under its write lock and <see cref="Save"/> under a
/// lock that keeps writers out. Properties may also be read or set outside those locks.
/// </remarks>
internal interface IDatabaseStore : IDisposable
{
    /// <summary>
    /// The file that keeps the tables, as a full path; null when they live in memory alone.
    /// </summary>
    string? FileName
    {
        get;
    }

    /// <summary>
    /// True to force each write to the disk before it is accepted.
    /// </summary>
    bool SyncToDisk
    {
        get; set;
    }

    /// <summary>
    /// Gets a value indicating whether an automatic checkpoint should be attempted.
    /// </summary>
    bool IsDirty
    {
        get;
    }

    /// <summary>
    /// The size in bytes of the changes kept outside the file.
    /// </summary>
    long LogLength
    {
        get;
    }

    /// <summary>
    /// Acquires the process-wide writer lock for this file, or a no-op lease for memory stores.
    /// </summary>
    IDisposable AcquireWriteLock(CancellationToken cancellationToken = default);

    /// <summary>
    /// Whether another process has changed the snapshot or change log since the last load or persist.
    /// </summary>
    bool HasExternalChanges { get; }

    /// <summary>
    /// Reads the tables as they were last made durable.
    /// </summary>
    /// <returns>
    /// The tables, in one set, every row unchanged.
    /// </returns>
    /// <exception cref="InvalidDataException">
    /// What is stored is damaged.
    /// </exception>
    DataSet Load();

    /// <summary>
    /// Makes a write durable before it is accepted.
    /// </summary>
    /// <param name="set">The tables, holding the write's pending changes.</param>
    /// <param name="schemaChanged">True when the write changed the schema, which a row log cannot record.</param>
    /// <param name="changedRows">The rows the write added, changed or deleted.</param>
    /// <exception cref="IOException">
    /// Persistence failed. A <see cref="StorageStateException"/> indicates that the log could not
    /// be restored to a known state and the write outcome is uncertain.
    /// </exception>
    void Persist(DataSet set, bool schemaChanged, IEnumerable<DataRow> changedRows);

    /// <summary>
    /// Saves every table and discards the log: a checkpoint.
    /// </summary>
    /// <param name="set">The tables.</param>
    /// <exception cref="IOException">
    /// The checkpoint failed. The snapshot may already have been replaced if log cleanup fails.
    /// </exception>
    void Save(DataSet set);
}
