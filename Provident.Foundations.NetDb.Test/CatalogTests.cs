using System.Data;
using Provident.Foundations.NetDb.Schema;

namespace Provident.Foundations.NetDb.Test;

public sealed class CatalogTests
{
    [Fact]
    public void Set_ReturnsDataSetUntilCatalogIsDisposed()
    {
        var set = new DataSet();
        var catalog = new Catalog(set);

        Assert.Same(set, catalog.Set);
        catalog.Dispose();

        Assert.Throws<ObjectDisposedException>(() => catalog.Set);
    }
}
