using System.Data.Common;
using Microsoft.EntityFrameworkCore.Storage;
using Provident.Foundations.NetDb.Data;

namespace Provident.Foundations.NetDb.EntityFramework;

/// <summary>
/// Provides the NetDB connection for the experimental EF Core relational provider.
/// </summary>
/// <remarks>
/// The provider is not complete and cannot yet be used to access a database.
/// </remarks>
public sealed class NetDbRelationalConnection : RelationalConnection
{
    /// <summary>
    /// Creates a relational connection from EF Core dependencies.
    /// </summary>
    /// <param name="dependencies">
    /// The connection dependencies.
    /// </param>
    public NetDbRelationalConnection(RelationalConnectionDependencies dependencies) : base(dependencies)
    {
    }

    /// <inheritdoc />
    protected override DbConnection CreateDbConnection() => new NetDbConnection(GetValidatedConnectionString());
}
