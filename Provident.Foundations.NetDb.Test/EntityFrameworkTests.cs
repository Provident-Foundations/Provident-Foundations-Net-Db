using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Provident.Foundations.NetDb.Data;
using Provident.Foundations.NetDb.EntityFramework;

namespace Provident.Foundations.NetDb.Test;

public sealed class EntityFrameworkTests
{
    [Fact]
    public void UseNetDb_ConfiguresTypedOptionsWithoutMutatingPriorOptions()
    {
        DbContextOptionsBuilder<TestContext> builder = new DbContextOptionsBuilder<TestContext>();
        Assert.Same(builder, builder.UseNetDb("Data Source=first.netdb"));
        var original = builder.Options;
        builder.UseNetDb("Data Source=second.netdb");

        Assert.Equal("Data Source=first.netdb", original.FindExtension<NetDbOptionsExtension>()!.ConnectionString);
        Assert.Equal("Data Source=second.netdb", builder.Options.FindExtension<NetDbOptionsExtension>()!.ConnectionString);
    }

    [Fact]
    public void UseNetDb_ReplacesConnectionAndPreservesOwnership()
    {
        using NetDbConnection connection = new NetDbConnection("Data Source=:memory:");
        DbContextOptionsBuilder builder = new DbContextOptionsBuilder();
        builder.UseNetDb("Data Source=first.netdb").UseNetDb(connection, contextOwnsConnection: true);
        var options = builder.Options.FindExtension<NetDbOptionsExtension>()!;
        Assert.Same(connection, options.Connection);
        Assert.True(options.IsConnectionOwned);
        Assert.Null(options.ConnectionString);

        builder.UseNetDb("Data Source=second.netdb");
        options = builder.Options.FindExtension<NetDbOptionsExtension>()!;
        Assert.Null(options.Connection);
        Assert.Equal("Data Source=second.netdb", options.ConnectionString);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Mode=Memory")]
    [InlineData("Data Source=test;Unknown=1")]
    public void UseNetDb_RejectsInvalidConnectionStrings(string connectionString)
    {
        Assert.ThrowsAny<ArgumentException>(() => new DbContextOptionsBuilder().UseNetDb(connectionString));
    }

    [Fact]
    public void UseNetDb_RejectsNullArguments()
    {
        Assert.Throws<ArgumentNullException>(() => NetDbContextOptionsBuilderExtensions.UseNetDb(null!, "Data Source=test"));
        Assert.Throws<ArgumentNullException>(() => new DbContextOptionsBuilder().UseNetDb((NetDbConnection)null!));
    }

    [Fact]
    public void Context_ResolvesNetDbConnection()
    {
        DbContextOptions<TestContext> options = new DbContextOptionsBuilder<TestContext>()
            .UseNetDb("Data Source=:memory:").Options;
        using TestContext context = new TestContext(options);

        Assert.IsType<NetDbConnection>(context.Database.GetDbConnection());
    }

    [Fact]
    public void Context_ResolvesNetDbConnectionFromInternalServiceProvider()
    {
        ServiceCollection collection = new ServiceCollection();
        new NetDbOptionsExtension().ApplyServices(collection);
        using ServiceProvider services = collection.BuildServiceProvider();
        DbContextOptions<TestContext> options = new DbContextOptionsBuilder<TestContext>()
            .UseInternalServiceProvider(services)
            .UseNetDb("Data Source=:memory:").Options;
        using TestContext context = new TestContext(options);

        Assert.IsType<NetDbConnection>(context.Database.GetDbConnection());
    }

    private sealed class TestContext(DbContextOptions<TestContext> options) : DbContext(options);
}
