using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace Provident.Foundations.NetDb.EntityFramework;

/// <summary>
/// Stores the relational options for the experimental NetDB EF Core provider.
/// </summary>
/// <remarks>The provider is not complete and cannot yet be used to access a database.</remarks>
public sealed class NetDbOptionsExtension : RelationalOptionsExtension
{
    private DbContextOptionsExtensionInfo? info;

    /// <summary>Creates an extension with default options.</summary>
    public NetDbOptionsExtension()
    {
    }

    private NetDbOptionsExtension(NetDbOptionsExtension source) : base(source)
    {
    }

    /// <inheritdoc />
    public override DbContextOptionsExtensionInfo Info => info ??= new ExtensionInfo(this);

    /// <inheritdoc />
    protected override RelationalOptionsExtension Clone() => new NetDbOptionsExtension(this);

    /// <inheritdoc />
    public override void ApplyServices(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        throw ProviderNotReady();
    }

    /// <inheritdoc />
    public override void Validate(IDbContextOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        throw ProviderNotReady();
    }

    private static NotSupportedException ProviderNotReady() => new(
        "The NetDB Entity Framework Core provider is not complete. Use NetDbConnection directly until provider services are implemented.");

    private sealed class ExtensionInfo(IDbContextOptionsExtension extension) : RelationalExtensionInfo(extension)
    {
        public override bool IsDatabaseProvider => true;

        public override string LogFragment => base.LogFragment;

        public override void PopulateDebugInfo(IDictionary<string, string> debugInfo) => debugInfo["NetDB"] = "1";

        public override bool ShouldUseSameServiceProvider(DbContextOptionsExtensionInfo other) => other is ExtensionInfo;
    }
}
