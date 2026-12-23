using Provident.Foundations.NetDb.Schema;
using Provident.Foundations.NetDb.Storage;

namespace Provident.Foundations.NetDb.Transactions;

/// <summary>
/// Runs writes under the write lock, persists them, and accepts them. Failures before persistence
/// are rolled back when possible; uncertain and post-commit failures make the instance unavailable.
/// </summary>
/// <param name="gate">The database's lock.</param>
/// <param name="tracker">Records the write's changes.</param>
/// <param name="catalog">The tables.</param>
/// <param name="store">Makes the changes durable.</param>
/// <param name="refresh">Reloads externally committed changes before the write body runs.</param>
/// <param name="checkpointFailed">Records automatic checkpoint failures.</param>
internal sealed class WriteCoordinator(DatabaseLock gate, ChangeTracker tracker, Catalog catalog, IDatabaseStore store,
    Action refresh, Action<Exception> checkpointFailed)
{
    /// <summary>
    /// The size in bytes past which the change log is checkpointed at the end of a write.
    /// </summary>
    public long CheckpointLogSize { get; set; } = 16 << 20;

    /// <summary>
    /// Runs <paramref name="body"/> under the write lock, or joins the write this thread already holds.
    /// </summary>
    /// <typeparam name="T">
    /// What <paramref name="body"/> returns.
    /// </typeparam>
    /// <param name="body">The work.</param>
    /// <param name="cancellationToken">Cancels before persistence; a canceled write is rolled back.</param>
    /// <returns>
    /// What <paramref name="body"/> returns.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// This thread holds the read lock, which cannot be raised to a write lock.
    /// </exception>
    /// <exception cref="AggregateException">
    /// The operation and its rollback both failed; the database is unavailable.
    /// </exception>
    /// <exception cref="DatabaseCommitException">
    /// The write committed but post-commit processing failed, or its persistence outcome is unknown.
    /// </exception>
    public T Write<T>(Func<T> body, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (gate.HoldsWrite)
        {
            T nestedResult = body();
            cancellationToken.ThrowIfCancellationRequested();
            return nestedResult;
        }

        if (gate.HoldsRead)
        {
            throw new InvalidOperationException("Cannot write inside Database.Read; do the whole operation in Write.");
        }

        gate.EnterWrite(cancellationToken);
        try
        {
            using IDisposable writerLock = store.AcquireWriteLock(cancellationToken);
            refresh();
            T result;
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                result = body();
                cancellationToken.ThrowIfCancellationRequested();
                store.Persist(catalog.Set, tracker.HasSchemaChanges, tracker.ChangedRows);
            }
            catch (Exception failure)
            {
                try
                {
                    tracker.Rollback(catalog.Set);
                }
                catch (Exception rollbackFailure)
                {
                    AggregateException combined = new AggregateException(
                        "The operation failed and undoing it failed too; the database is unavailable.", failure, rollbackFailure);
                    if (failure is StorageStateException)
                    {
                        DatabaseCommitException uncertainRollback = new DatabaseCommitException(DatabaseCommitOutcome.Unknown,
                            "The write outcome is unknown and rollback failed; dispose and reopen the database.", combined);
                        gate.MarkUnavailable(uncertainRollback);
                        throw uncertainRollback;
                    }
                    gate.MarkUnavailable(combined);
                    throw combined;
                }
                if (failure is StorageStateException)
                {
                    DatabaseCommitException uncertain = new DatabaseCommitException(DatabaseCommitOutcome.Unknown,
                        "The write outcome is unknown; dispose and reopen the database.", failure);
                    gate.MarkUnavailable(uncertain);
                    throw uncertain;
                }
                throw;
            }
            try
            {
                tracker.Commit();
            }
            catch (Exception failure)
            {
                DatabaseCommitException committed = new DatabaseCommitException(DatabaseCommitOutcome.Committed,
                    "The write reached its commit point but could not be accepted in memory; the database is unavailable.", failure);
                gate.MarkUnavailable(committed);
                throw committed;
            }
            try
            {
                if (store.FileName is not null && store.LogLength > CheckpointLogSize)
                {
                    store.Save(catalog.Set);
                }
            }
            catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
            {
                // The write is already in the log. A StorageStateException (an IOException) means the snapshot's
                // outcome is unknown, so the database goes unavailable and reopening recovers from the log.
                if (failure is StorageStateException)
                {
                    gate.MarkUnavailable(failure);
                }

                checkpointFailed(failure);
            }
            catch (Exception failure)
            {
                checkpointFailed(failure);
                DatabaseCommitException committed = new DatabaseCommitException(DatabaseCommitOutcome.Committed,
                    "The write committed, but an unexpected checkpoint failure made the database unavailable.", failure);
                gate.MarkUnavailable(committed);
                throw committed;
            }
            return result;
        }
        finally
        {
            tracker.Reset();
            gate.ExitWrite();
        }
    }
}
