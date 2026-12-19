using Microsoft.EntityFrameworkCore.Migrations;

namespace Provident.Foundations.NetDb.EntityFramework;

/// <summary>
/// Tracks applied migrations for the NetDB EF Core provider.
/// </summary>
/// <remarks>
/// The provider is not complete and does not support EF Core migrations yet.
/// </remarks>
public sealed class NetDbHistoryRepository : HistoryRepository
{
    private const string NotSupportedMessage = "The NetDB provider does not support EF Core migrations yet.";

    /// <summary>
    /// Initializes a new instance of the <see cref="NetDbHistoryRepository"/> class.
    /// </summary>
    /// <param name="dependencies">
    /// The history repository dependencies.
    /// </param>
    public NetDbHistoryRepository(HistoryRepositoryDependencies dependencies) : base(dependencies)
    {
    }

    /// <inheritdoc />
    public override LockReleaseBehavior LockReleaseBehavior => LockReleaseBehavior.Connection;

    /// <inheritdoc />
    public override IMigrationsDatabaseLock AcquireDatabaseLock() => throw new NotSupportedException(NotSupportedMessage);

    /// <inheritdoc />
    public override Task<IMigrationsDatabaseLock> AcquireDatabaseLockAsync(CancellationToken cancellationToken = default) =>
        throw new NotSupportedException(NotSupportedMessage);

    /// <inheritdoc />
    protected override string ExistsSql => throw new NotSupportedException(NotSupportedMessage);

    /// <inheritdoc />
    protected override bool InterpretExistsResult(object? value) => throw new NotSupportedException(NotSupportedMessage);

    /// <inheritdoc />
    public override string GetCreateIfNotExistsScript() => throw new NotSupportedException(NotSupportedMessage);

    /// <inheritdoc />
    public override string GetBeginIfNotExistsScript(string migrationId) => throw new NotSupportedException(NotSupportedMessage);

    /// <inheritdoc />
    public override string GetBeginIfExistsScript(string migrationId) => throw new NotSupportedException(NotSupportedMessage);

    /// <inheritdoc />
    public override string GetEndIfScript() => throw new NotSupportedException(NotSupportedMessage);
}
