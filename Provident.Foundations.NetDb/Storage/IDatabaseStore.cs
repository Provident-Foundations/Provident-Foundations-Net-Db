using System.Data;

namespace Provident.Foundations.NetDb.Storage;

/// <summary>
/// Where a database's tables are kept between runs, and how each write is made durable.
/// </summary>
/// <remarks>
/// Every member but <see cref="Load"/> and <see cref="IDisposable.Dispose"/> is called under the
/// database's lock: <see cref="Persist"/> under the write lock, and <see cref="Save"/> under a
/// lock that keeps writers out.
/// </remarks>
internal interface IDatabaseStore : IDisposable
{
    /// <summary>
    /// The file that keeps the tables, as a full path; null when they live in memory alone.
    /// </summary>
    string? FileName { get; }

    /// <summary>
    /// True to force each write to the disk before it is accepted.
    /// </summary>
    bool SyncToDisk { get; set; }

    /// <summary>
    /// True while changes are durable only in a log, not yet in the file.
    /// </summary>
    bool IsDirty { get; }

    /// <summary>
    /// The size in bytes of the changes kept outside the file.
    /// </summary>
    long LogLength { get; }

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
    /// The write could not be made durable; it is then undone.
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
