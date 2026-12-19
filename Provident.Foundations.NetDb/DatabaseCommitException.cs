namespace Provident.Foundations.NetDb;

/// <summary>
/// Describes a write whose outcome cannot be reported as an ordinary rollback.
/// </summary>
public sealed class DatabaseCommitException : InvalidOperationException
{
    /// <summary>
    /// Initializes a commit exception.
    /// </summary>
    /// <param name="outcome">The known outcome of the write.</param>
    /// <param name="message">The reason the database must be reopened.</param>
    /// <param name="innerException">The underlying failure.</param>
    internal DatabaseCommitException(DatabaseCommitOutcome outcome, string message, Exception innerException)
        : base(message, innerException) => Outcome = outcome;

    /// <summary>
    /// Gets the known outcome of the write.
    /// </summary>
    public DatabaseCommitOutcome Outcome
    {
        get;
    }
}

/// <summary>
/// The known outcome of a write that failed during or after persistence.
/// </summary>
public enum DatabaseCommitOutcome
{
    /// <summary>The write reached its commit point, but post-commit processing failed.</summary>
    Committed,

    /// <summary>The write may or may not have been persisted.</summary>
    Unknown
}
