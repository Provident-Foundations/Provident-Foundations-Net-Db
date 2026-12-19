using System.Data.Common;

namespace Provident.Foundations.NetDb.Data;

/// <summary>
/// Makes NetDb's ADO.NET objects, for code that is written against <see cref="DbProviderFactory"/>.
/// </summary>
/// <remarks>
/// Register it once with <c>DbProviderFactories.RegisterFactory("NetDb", NetDbProviderFactory.Instance)</c>
/// to reach it by name.
/// </remarks>
public sealed class NetDbProviderFactory : DbProviderFactory
{
    /// <summary>
    /// The one factory.
    /// </summary>
    public static readonly NetDbProviderFactory Instance = new();

    /// <summary>
    /// Makes the one factory.
    /// </summary>
    private NetDbProviderFactory()
    {
    }

    /// <summary>
    /// Gets or sets the connection string.
    /// </summary>
    public string? ConnectionString
    {
        get; set;
    }

    /// <summary>
    /// True: <see cref="CreateDataAdapter"/> makes a <see cref="NetDbDataAdapter"/>.
    /// </summary>
    public override bool CanCreateDataAdapter => true;

    /// <inheritdoc/>
    public override DbCommand CreateCommand() => new NetDbCommand();

    /// <inheritdoc/>
    public override DbConnection CreateConnection() => new NetDbConnection();

    /// <inheritdoc/>
    public override DbConnectionStringBuilder CreateConnectionStringBuilder() => new NetDbConnectionStringBuilder();

    /// <inheritdoc/>
    public override DbDataAdapter CreateDataAdapter() => new NetDbDataAdapter();

    /// <summary>
    /// 
    /// </summary>
    public NetDbDataProvider CreateDataProvider() => new NetDbDataProvider();
    /// <summary>
    /// 
    /// </summary>
    /// <param name="connectionString"></param>
    /// <returns></returns>
    public NetDbDataProvider CreateDataProvider(string connectionString) => new NetDbDataProvider(connectionString);

    /// <inheritdoc/>
    public override DbParameter CreateParameter() => new NetDbParameter();

}
