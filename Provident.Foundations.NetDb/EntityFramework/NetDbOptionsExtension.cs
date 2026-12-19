using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata.Conventions.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.EntityFrameworkCore.Update;
using Microsoft.Extensions.DependencyInjection;

namespace Provident.Foundations.NetDb.EntityFramework;

/// <summary>
/// Stores the relational options for the experimental NetDB EF Core provider.
/// </summary>
public sealed class NetDbOptionsExtension : RelationalOptionsExtension
{
    #region Private Member Declarations
    /// <summary>
    /// The extension informaton instanc.
    /// </summary>
    private DbContextOptionsExtensionInfo? _info;
    #endregion

    #region Constructors
    /// <summary>
    /// Creates an extension with default options.
    /// </summary>
    public NetDbOptionsExtension()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NetDbOptionsExtension"/> class by copying options from an existing instance.
    /// </summary>
    /// <param name="source"></param>
    private NetDbOptionsExtension(NetDbOptionsExtension source) : base(source)
    {
    }
    #endregion

    #region Public Properties
    /// <inheritdoc />
    public override DbContextOptionsExtensionInfo Info => _info ??= new ExtensionInfo(this);
    #endregion

    #region Public Method Overrides
    /// <inheritdoc />
    protected override RelationalOptionsExtension Clone() => new NetDbOptionsExtension(this);

    /// <inheritdoc />
    public override void ApplyServices(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        new EntityFrameworkRelationalServicesBuilder(services)
            .TryAdd<LoggingDefinitions, NetDbLoggingDefinitions>()
            .TryAdd<ISqlGenerationHelper, RelationalSqlGenerationHelper>()
            .TryAdd<IUpdateSqlGenerator, NetDbUpdateSqlGenerator>()
            .TryAdd<IModificationCommandBatchFactory, NetDbModificationCommandBatchFactory>()
            .TryAdd<IRelationalDatabaseCreator, NetDbRelationalDatabaseCreator>()
            .TryAdd<IHistoryRepository, NetDbHistoryRepository>()
            .TryAdd<IRelationalConnection, NetDbRelationalConnection>()
            .TryAdd<IRelationalTypeMappingSource, NetDbRelationalTypeMappingSource>()
            .TryAdd<IProviderConventionSetBuilder, NetDbConventionSetBuilder>()
            .TryAdd<Microsoft.EntityFrameworkCore.Storage.IDatabaseProvider, NetDbDatabaseProvider>()
            .TryAddCoreServices();
    }

    /// <inheritdoc />
    public override void Validate(IDbContextOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
    }
    #endregion

    /// <summary>
    /// Represents the extension information
    /// </summary>
    /// <param name="extension"></param>
    private sealed class ExtensionInfo(IDbContextOptionsExtension extension) : RelationalExtensionInfo(extension)
    {
        /// <summary>
        /// Gets a value indicating whether this provider is a database provider.
        /// </summary>
        public override bool IsDatabaseProvider => true;

        public override string LogFragment => base.LogFragment;

        public override void PopulateDebugInfo(IDictionary<string, string> debugInfo) => debugInfo["NetDB"] = "1";

        public override bool ShouldUseSameServiceProvider(DbContextOptionsExtensionInfo other) => other is ExtensionInfo;
    }
}
