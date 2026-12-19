namespace Provident.Foundations.NetDb.Transactions;

/// <summary>
/// Many readers or one writer, joined rather than re-entered by a thread that already holds it.
/// </summary>
/// <remarks>
/// The lock itself is not recursive: <see cref="Read{T}(Func{T})"/> and the write coordinator check what
/// the calling thread holds and run inside it instead of entering again.
/// </remarks>
internal sealed class DatabaseLock : IDisposable
{
    private readonly ReaderWriterLockSlim _gate = new(LockRecursionPolicy.NoRecursion);
    private Exception? _unavailableReason;

    /// <summary>
    /// Whether an error has made the database unsafe to use.
    /// </summary>
    public bool IsUnavailable => Volatile.Read(ref _unavailableReason) is not null;

    /// <summary>
    /// Prevents further operations after an inconsistent or uncertain state.
    /// </summary>
    public void MarkUnavailable(Exception reason) => Interlocked.CompareExchange(ref _unavailableReason, reason, null);

    private void ThrowIfUnavailable()
    {
        if (Volatile.Read(ref _unavailableReason) is Exception reason)
        {
            throw new InvalidOperationException("The database is unavailable after a failure; dispose it and reopen it.", reason);
        }
    }

    /// <summary>
    /// True when this thread holds the read lock.
    /// </summary>
    public bool HoldsRead => _gate.IsReadLockHeld;

    /// <summary>
    /// True when this thread holds the write lock.
    /// </summary>
    public bool HoldsWrite => _gate.IsWriteLockHeld;

    /// <summary>
    /// True when this thread holds either lock.
    /// </summary>
    public bool HoldsAny => _gate.IsReadLockHeld || _gate.IsWriteLockHeld;

    /// <summary>
    /// Runs <paramref name="body"/> while holding the read lock, or inside the lock this thread already holds.
    /// </summary>
    /// <typeparam name="T">
    /// What <paramref name="body"/> returns.
    /// </typeparam>
    /// <param name="body">The work.</param>
    /// <returns>
    /// What <paramref name="body"/> returns.
    /// </returns>
    public T Read<T>(Func<T> body) => Read(body, CancellationToken.None);

    /// <summary>
    /// Runs <paramref name="body"/> while holding the read lock, allowing a waiting call to cancel.
    /// </summary>
    public T Read<T>(Func<T> body, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (HoldsAny)
        {
            ThrowIfUnavailable();
            return body();
        }
        while (!_gate.TryEnterReadLock(TimeSpan.FromMilliseconds(50)))
        {
            cancellationToken.ThrowIfCancellationRequested();
        }
        try
        {
            ThrowIfUnavailable();
            cancellationToken.ThrowIfCancellationRequested();
            return body();
        }
        finally
        {
            _gate.ExitReadLock();
        }
    }

    /// <summary>
    /// Takes the write lock, waiting for readers and any writer to leave; a waiting call may cancel.
    /// </summary>
    public void EnterWrite(CancellationToken cancellationToken = default)
    {
        while (!_gate.TryEnterWriteLock(TimeSpan.FromMilliseconds(50)))
        {
            cancellationToken.ThrowIfCancellationRequested();
        }
        try
        {
            ThrowIfUnavailable();
            cancellationToken.ThrowIfCancellationRequested();
        }
        catch
        {
            _gate.ExitWriteLock();
            throw;
        }
    }

    /// <summary>
    /// Releases the write lock.
    /// </summary>
    public void ExitWrite() => _gate.ExitWriteLock();

    /// <summary>
    /// Refuses a call that takes a lock itself where it cannot, inside a read or write.
    /// </summary>
    /// <param name="operation">The call, for the error message.</param>
    /// <exception cref="InvalidOperationException">
    /// This thread holds a lock.
    /// </exception>
    public void RequireNone(string operation)
    {
        if (HoldsAny)
        {
            throw new InvalidOperationException($"{operation} cannot be called inside Database.Read or Database.Write.");
        }
    }

    /// <summary>
    /// Releases the lock's resources. No thread may hold it.
    /// </summary>
    public void Dispose() => _gate.Dispose();
}
