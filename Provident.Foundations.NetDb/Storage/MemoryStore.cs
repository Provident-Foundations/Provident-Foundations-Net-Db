using System.Data;

namespace Provident.Foundations.NetDb.Storage;

/// <summary>
/// The store of a database that lives in memory alone: it keeps nothing, so every write is as
/// durable as it will ever be.
/// </summary>
internal sealed class MemoryStore : IDatabaseStore
{
    /// <inheritdoc/>
    public string? FileName => null;

    /// <inheritdoc/>
    public bool SyncToDisk
    {
        get => false;
        set
        {
        }
    }

    /// <inheritdoc/>
    public bool IsDirty => false;

    /// <inheritdoc/>
    public long LogLength => 0;

    /// <inheritdoc/>
    public bool HasExternalChanges => false;

    /// <inheritdoc/>
    public IDisposable AcquireWriteLock(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return EmptyLease.Instance;
    }

    /// <inheritdoc/>
    public DataSet Load() => new();

    /// <inheritdoc/>
    public void Persist(DataSet set, bool schemaChanged, IEnumerable<DataRow> changedRows)
    {
    }

    /// <inheritdoc/>
    /// <exception cref="InvalidOperationException">
    /// Always: there is nowhere to save to.
    /// </exception>
    public void Save(DataSet set) =>
        throw new InvalidOperationException("This database lives in memory alone; open it with a file name to checkpoint it.");

    /// <inheritdoc/>
    public void Dispose()
    {
    }

    private sealed class EmptyLease : IDisposable
    {
        public static readonly EmptyLease Instance = new();

        public void Dispose()
        {
        }
    }
}
