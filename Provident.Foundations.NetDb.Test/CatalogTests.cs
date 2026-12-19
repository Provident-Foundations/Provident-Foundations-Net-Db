using System.Data;
using Provident.Foundations.NetDb.Schema;

namespace Provident.Foundations.NetDb.Test;

public sealed class CatalogTests
{
    [Fact]
    public void Set_ReturnsDataSetUntilCatalogIsDisposed()
    {
        DataSet set = new DataSet();
        Catalog catalog = new Catalog(set);

        Assert.Same(set, catalog.Set);
        catalog.Dispose();

        Assert.Throws<ObjectDisposedException>(() => catalog.Set);
    }
}
