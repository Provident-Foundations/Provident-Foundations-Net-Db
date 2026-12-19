using Microsoft.EntityFrameworkCore.Storage;
using Provident.Foundations.IO;
using Provident.Foundations.NetDb.Data;

namespace Provident.Foundations.NetDb.EntityFramework;

/// <summary>
/// Creates and deletes databases for the NetDB EF Core provider.
/// </summary>
/// <remarks>
/// The provider is not complete. Existence checks are supported; creating, deleting, and inspecting the database
/// schema through EF Core is not.
/// </remarks>
public sealed class NetDbRelationalDatabaseCreator : RelationalDatabaseCreator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="NetDbRelationalDatabaseCreator"/> class.
    /// </summary>
    /// <param name="dependencies">
    /// The database creator dependencies.
    /// </param>
    public NetDbRelationalDatabaseCreator(RelationalDatabaseCreatorDependencies dependencies) : base(dependencies)
    {
    }

    /// <inheritdoc />
    public override bool Exists()
    {
        var dataSource = Dependencies.Connection.DbConnection.DataSource;
        return dataSource == ":memory:" || File.Exists(dataSource);
    }

    /// <inheritdoc />
    public override bool HasTables()
    {
        NetDbConnection connection = (NetDbConnection)Dependencies.Connection.DbConnection;
        if (connection is null || connection.InnerDatabase is null)
        {
            return false;
        }
        else
        {
            return connection.InnerDatabase.TableNames.Count > 0;
        }
    }


    /// <inheritdoc />
    public override void Create()
    {
        var dataSource = Dependencies.Connection.DbConnection.DataSource;
        if (Dependencies.Connection.DbConnection is null)
        {
            if (dataSource != ":memory:" && !File.Exists(dataSource))
            {
                File.Create(dataSource).Dispose();
            }
        }
    }

    /// <inheritdoc/>
    public override async Task CreateAsync(CancellationToken cancellationToken = default)
    {
        await Task.Yield();
        var dataSource = Dependencies.Connection.DbConnection.DataSource;
        if (Dependencies.Connection.DbConnection is null)
        {
            if (dataSource != ":memory:" && !File.Exists(dataSource))
            {
                File.Create(dataSource).Dispose();
            }
        }
    }

    /// <inheritdoc />
    public override void Delete()
    {
        var dataSource = Dependencies.Connection.DbConnection.DataSource;
        if (Dependencies.Connection.DbConnection is null)
        {
            if (dataSource != ":memory:" && File.Exists(dataSource))
            {
                SafeIO.DeleteFile(dataSource);
            }
        }
    }

    /// <inheritdoc />
    public override void CreateTables()
    {

    }
}
