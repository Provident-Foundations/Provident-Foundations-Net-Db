using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.TestUtilities;
using Microsoft.Extensions.DependencyInjection;
using Provident.Foundations.NetDb.EntityFramework;

namespace Provident.Foundations.NetDb.Test;

public sealed class EntityFrameworkServiceCollectionTests : RelationalServiceCollectionExtensionsTestBase
{
    public EntityFrameworkServiceCollectionTests() : base(NetDbTestHelpers.Instance)
    {
    }

    private sealed class NetDbTestHelpers : RelationalTestHelpers
    {
        public static NetDbTestHelpers Instance { get; } = new();

        public override IServiceCollection AddProviderServices(IServiceCollection services)
        {
            new NetDbOptionsExtension().ApplyServices(services);
            return services;
        }

        public override DbContextOptionsBuilder UseProviderOptions(DbContextOptionsBuilder optionsBuilder) =>
            optionsBuilder.UseNetDb("Data Source=:memory:");

        public override LoggingDefinitions LoggingDefinitions { get; } = new NetDbLoggingDefinitions();
    }
}
