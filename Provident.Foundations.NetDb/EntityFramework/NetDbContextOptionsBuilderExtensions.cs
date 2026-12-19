using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Provident.Foundations.NetDb.Data;

namespace Provident.Foundations.NetDb.EntityFramework;

/// <summary>
/// Configures the experimental NetDB EF Core provider.
/// </summary>
/// <remarks>
/// The provider is not complete and cannot yet be used to access a database.
/// </remarks>
public static class NetDbContextOptionsBuilderExtensions
{
    /// <summary>
    /// Configures a NetDB connection string.
    /// </summary>
    /// <param name="optionsBuilder">
    /// The options to configure.
    /// </param>
    /// <param name="connectionString">
    /// A NetDB connection string.
    /// </param>
    /// <returns>
    /// The same builder.
    /// </returns>
    public static DbContextOptionsBuilder UseNetDb(this DbContextOptionsBuilder optionsBuilder, string connectionString)
    {
        ArgumentNullException.ThrowIfNull(optionsBuilder);
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        NetDbConnectionStringBuilder parsed = new NetDbConnectionStringBuilder(connectionString);
        ArgumentException.ThrowIfNullOrWhiteSpace(parsed.DataSource, nameof(connectionString));

        var extension = optionsBuilder.Options.FindExtension<NetDbOptionsExtension>()
            ?? new NetDbOptionsExtension();

        ((IDbContextOptionsBuilderInfrastructure)optionsBuilder).AddOrUpdateExtension(
            (NetDbOptionsExtension)extension.WithConnectionString(connectionString));
        return optionsBuilder;
    }

    /// <summary>
    /// Configures an existing NetDB connection.
    /// </summary>
    /// <param name="optionsBuilder">
    /// The options to configure.
    /// </param>
    /// <param name="connection">
    /// The connection to use.
    /// </param>
    /// <param name="contextOwnsConnection">
    /// Whether the context should dispose the connection.
    /// </param>
    /// <returns>
    /// The same builder.
    /// </returns>
    public static DbContextOptionsBuilder UseNetDb(this DbContextOptionsBuilder optionsBuilder, NetDbConnection connection, bool contextOwnsConnection = false)
    {
        ArgumentNullException.ThrowIfNull(optionsBuilder);
        ArgumentNullException.ThrowIfNull(connection);

        var extension = optionsBuilder.Options.FindExtension<NetDbOptionsExtension>()
            ?? new NetDbOptionsExtension();

        ((IDbContextOptionsBuilderInfrastructure)optionsBuilder).AddOrUpdateExtension(
            (NetDbOptionsExtension)extension.WithConnection(connection, contextOwnsConnection));

        return optionsBuilder;
    }

    /// <summary>
    /// Configures a NetDB connection string for a typed context.
    /// </summary>
    /// <typeparam name="TContext">
    /// The context type.
    /// </typeparam>
    /// <param name="optionsBuilder">
    /// The options to configure.
    /// </param>
    /// <param name="connectionString">
    /// A NetDB connection string.
    /// </param>
    /// <returns>
    /// The same builder.
    /// </returns>
    public static DbContextOptionsBuilder<TContext> UseNetDb<TContext>(this DbContextOptionsBuilder<TContext> optionsBuilder, string connectionString)
        where TContext : DbContext
    {
        UseNetDb((DbContextOptionsBuilder)optionsBuilder, connectionString);
        return optionsBuilder;
    }

    /// <summary>
    /// Configures an existing NetDB connection for a typed context.
    /// </summary>
    /// <typeparam name="TContext">
    /// The context type.
    /// </typeparam>
    /// <param name="optionsBuilder">
    /// The options to configure.
    /// </param>
    /// <param name="connection">
    /// The connection to use.
    /// </param>
    /// <param name="contextOwnsConnection">
    /// Whether the context should dispose the connection.
    /// </param>
    /// <returns>
    /// The same builder.
    /// </returns>
    public static DbContextOptionsBuilder<TContext> UseNetDb<TContext>(this DbContextOptionsBuilder<TContext> optionsBuilder, NetDbConnection connection, bool contextOwnsConnection = false)
        where TContext : DbContext
    {
        UseNetDb((DbContextOptionsBuilder)optionsBuilder, connection, contextOwnsConnection);
        return optionsBuilder;
    }
}
