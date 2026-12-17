using System.Data;

namespace Provident.Foundations.NetDb;

/// <summary>
/// Gives code direct, thread-safe access to a database's tables, inside reads and all-or-nothing writes.
/// </summary>
/// <remarks>
/// Many threads may read at once; one writes at a time, and nobody reads while it does. Rows refuse
/// to change except inside a write. Each top-level write records how to undo every schema change it
/// makes and leaves its row changes pending. A failure before persistence normally rolls back; a
/// <see cref="DatabaseCommitException"/> instead reports a committed or unknown outcome and makes
/// the instance unavailable. A file-backed database can be disposed and reopened to inspect its
/// recovered state; an in-memory database cannot be recovered this way. Inside a write, delete rows with
/// <see cref="DataRow.Delete"/>; <see cref="DataRowCollection.Remove"/>, <see cref="DataTable.Clear"/>,
/// AcceptChanges and RejectChanges cannot be undone and throw. A read or write begun inside another
/// on the same thread joins it.
/// </remarks>
public interface ITransactionalDatabase
{
    /// <summary>
    /// Runs <paramref name="body"/> while holding the read lock, which other readers share and writers wait for.
    /// </summary>
    /// <remarks>
    /// Inside a read or write already held by this thread, <paramref name="body"/> simply runs.
    /// </remarks>
    /// <typeparam name="T">
    /// What <paramref name="body"/> returns.
    /// </typeparam>
    /// <param name="body">The work; it may use <see cref="Table"/> but must not change rows.</param>
    /// <returns>
    /// What <paramref name="body"/> returns.
    /// </returns>
    T Read<T>(Func<T> body);

    /// <summary>
    /// Runs <paramref name="body"/> while holding the read lock; see <see cref="Read{T}"/>.
    /// </summary>
    /// <param name="body">The work; it may use <see cref="Table"/> but must not change rows.</param>
    void Read(Action body);

    /// <summary>
    /// Runs <paramref name="body"/> while holding the write lock, all or nothing.
    /// </summary>
    /// <remarks>
    /// When <paramref name="body"/> returns, its changes are saved, if the database is kept in a
    /// file, and its row changes accepted. Failures before persistence are rolled back when possible.
    /// A <see cref="DatabaseCommitException"/> reports a committed or unknown outcome; do not retry
    /// without reopening and checking the data. A failed rollback also makes the instance unavailable.
    /// An in-memory-only database cannot be recovered by reopening. An automatic checkpoint can
    /// fail after a write commits; inspect <see cref="Database.LastCheckpointException"/>. Inside a
    /// write already held by this thread, <paramref name="body"/> joins that write.
    /// </remarks>
    /// <typeparam name="T">
    /// What <paramref name="body"/> returns.
    /// </typeparam>
    /// <param name="body">The work; it may use <see cref="Table"/>, change rows and call the schema methods.</param>
    /// <returns>
    /// What <paramref name="body"/> returns.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// This thread holds the read lock, which cannot be raised to a write lock.
    /// </exception>
    /// <exception cref="AggregateException">
    /// <paramref name="body"/> failed and undoing it failed too; the database is unavailable.
    /// </exception>
    /// <exception cref="DatabaseCommitException">
    /// The write reached its commit point but post-commit processing failed, or its persistence
    /// outcome is unknown.
    /// </exception>
    T Write<T>(Func<T> body);

    /// <summary>
    /// Runs a synchronous write on a worker thread. Cancellation while waiting for the lock or before
    /// persistence rolls back the write; the body may also observe the token to stop promptly.
    /// Once persistence starts, the write is allowed to finish so cancellation cannot leave an
    /// uncertain partial commit.
    /// </summary>
    /// <param name="body">The work, which may observe the cancellation token.</param>
    /// <param name="cancellationToken">Requests cancellation before the write commits.</param>
    /// <returns>What <paramref name="body"/> returns.</returns>
    /// <exception cref="OperationCanceledException">Cancellation was requested before persistence began.</exception>
    Task<T> WriteAsync<T>(Func<CancellationToken, T> body, CancellationToken cancellationToken = default);

    /// <summary>
    /// Runs <paramref name="body"/> while holding the write lock, all or nothing; see <see cref="Write{T}"/>.
    /// </summary>
    /// <param name="body">The work; it may use <see cref="Table"/>, change rows and call the schema methods.</param>
    void Write(Action body);

    /// <summary>
    /// Gets a live table by name, ignoring case, for use inside <see cref="Read{T}"/> or <see cref="Write{T}"/>.
    /// </summary>
    /// <remarks>
    /// Do not retain the table, its rows, or mutable cell values outside the callback. Change schema
    /// only through <see cref="IDatabaseSchema"/>; direct schema and metadata changes are not tracked
    /// and cannot be rolled back. Use <see cref="Database.GetTableSnapshot"/> for a detached read.
    /// </remarks>
    /// <param name="name">The table's name.</param>
    /// <returns>
    /// The table. Use it only until the read or write ends.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// This thread holds neither lock, or there is no such table.
    /// </exception>
    DataTable Table(string name);
}
