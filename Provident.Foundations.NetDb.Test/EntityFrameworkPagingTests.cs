using Microsoft.EntityFrameworkCore;
using Provident.Foundations.NetDb.Data;
using Provident.Foundations.NetDb.EntityFramework;

namespace Provident.Foundations.NetDb.Test;

/// <summary>
/// The paging SQL Entity Framework writes for Skip and Take, which the SELECT parser must read.
/// </summary>
public sealed class EntityFrameworkPagingTests
{
    private static PagingContext Numbers()
    {
        NetDbConnection connection = new NetDbConnection("Data Source=:memory:");
        connection.Open();
        using (NetDbCommand create = connection.CreateCommand())
        {
            create.CommandText = """
                                 CREATE TABLE Numbers (Id INT PRIMARY KEY, Name VARCHAR(20) NOT NULL);
                                 INSERT INTO Numbers (Id, Name) VALUES (1, 'a'), (2, 'b'), (3, 'c'), (4, 'd'), (5, 'e')
                                 """;
            create.ExecuteNonQuery();
        }

        return new PagingContext(new DbContextOptionsBuilder<PagingContext>().UseNetDb(connection).Options);
    }

    [Fact]
    public void SkipAndTake_UseOffsetAndFetch()
    {
        using PagingContext context = Numbers();

        Assert.Equal([2, 3], context.Items.OrderBy(i => i.Id).Skip(1).Take(2).Select(i => i.Id).ToList());
    }

    [Fact]
    public void Skip_UsesOffsetAlone()
    {
        using PagingContext context = Numbers();

        Assert.Equal([4, 5], context.Items.OrderBy(i => i.Id).Skip(3).Select(i => i.Id).ToList());
    }

    [Fact]
    public void Take_UsesFetchWithoutOffset()
    {
        using PagingContext context = Numbers();

        Assert.Equal([1, 2], context.Items.OrderBy(i => i.Id).Take(2).Select(i => i.Id).ToList());
    }

    [Fact]
    public void First_UsesFetchWithoutOffset()
    {
        using PagingContext context = Numbers();

        Assert.Equal("a", context.Items.OrderBy(i => i.Id).First().Name);
        Assert.Equal("c", context.Items.OrderBy(i => i.Id).Skip(2).FirstOrDefault()?.Name);
    }

    [Fact]
    public void Take_WithAParameter_PagesTheRows()
    {
        using PagingContext context = Numbers();
        int page = 2;
        int size = 2;

        Assert.Equal([3, 4], context.Items.OrderBy(i => i.Id).Skip(page * size - size).Take(size).Select(i => i.Id).ToList());
    }

    private sealed class Item
    {
        public int Id
        {
            get; set;
        }

        public string Name { get; set; } = "";
    }

    private sealed class PagingContext(DbContextOptions<PagingContext> options) : DbContext(options)
    {
        public DbSet<Item> Items => Set<Item>();

        protected override void OnModelCreating(ModelBuilder modelBuilder) =>
            modelBuilder.Entity<Item>().ToTable("Numbers");
    }
}
