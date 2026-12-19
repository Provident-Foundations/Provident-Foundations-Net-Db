using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;

namespace Provident.Foundations.NetDb.EntityFramework;

/// <summary>
/// Provides the instances of the <see cref="Database"/> for the Entity Framework.
/// </summary>
public sealed class NetDbDatabaseProvider : IDatabaseProvider
{
    private const string NetDbName = "Provident.Foundations.NetDb.NetDbProvider";

    /// <summary>
    /// Gets the unique name used to identify the database provider. This should be the same as the NuGet 
    /// package name for the provider's runtime.
    /// </summary>
    /// <value>
    /// A string containing the name value.
    /// </value>
    public string Name => NetDbName;

    /// <summary>
    ///     Gets a value indicating whether this database provider has been configured for a given context.
    /// </summary>
    /// <param name="options">The options for the context.</param>
    /// <returns><see langword="true" /> if the database provider has been configured, otherwise <see langword="false" />.</returns>
    public bool IsConfigured(IDbContextOptions options)
    {
        return options.FindExtension<NetDbOptionsExtension>() is not null;
    }
}
