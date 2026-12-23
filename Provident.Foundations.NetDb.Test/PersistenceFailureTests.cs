using System.Data;
using Provident.Foundations.NetDb.Storage;

namespace Provident.Foundations.NetDb.Test;

public sealed class PersistenceFailureTests
{
    private sealed class NoOpLease : IDisposable
    {
        public void Dispose()
        {
        }
    }

    [Fact]
    public void PersistenceFailure_RollsBackRowsAndAllowsSubsequentWrites()
    {
        FailingStore store = new FailingStore();
        using Database db = new Database(store);
        db.Execute("CREATE TABLE t (id INT PRIMARY KEY, value INT); INSERT INTO t VALUES (1, 10)");
        store.FailNextPersist = true;

        IOException error = Assert.Throws<IOException>(() => db.Execute("UPDATE t SET value = 20 WHERE id = 1; INSERT INTO t VALUES (2, 30)"));

        Assert.Equal("Injected persistence failure.", error.Message);
        Assert.Equal(10, db.Scalar("SELECT value FROM t WHERE id = 1"));
        Assert.Equal(1, db.Scalar("SELECT COUNT(*) FROM t"));
        db.Execute("INSERT INTO t VALUES (3, 40)");
        Assert.Equal(2, db.Scalar("SELECT COUNT(*) FROM t"));
    }

    [Fact]
    public void PersistenceFailure_RollsBackSchemaAndRowsTogether()
    {
        FailingStore store = new FailingStore();
        using Database db = new Database(store);
        db.Execute("CREATE TABLE t (id INT); INSERT INTO t VALUES (1)");
        store.FailNextPersist = true;

        Assert.Throws<IOException>(() => db.Execute("ALTER TABLE t ADD value INT DEFAULT 5; INSERT INTO t (id) VALUES (2)"));

        db.Read(() =>
        {
            Assert.False(db.Table("t").Columns.Contains("value"));
            Assert.Single(db.Table("t").Rows.Cast<DataRow>());
            Assert.Equal(1, db.Table("t").Rows[0]["id"]);
        });
    }

    [Fact]
    public void Dispose_AfterFailedFinalCheckpoint_IsNoOpWhenCalledAgain()
    {
        CheckpointFailingStore store = new CheckpointFailingStore();
        Database db = new Database(store);

        Assert.Throws<IOException>(() => db.Dispose());
        db.Dispose();

        Assert.Equal(1, store.SaveCalls);
    }

    private sealed class CheckpointFailingStore : IDatabaseStore
    {
        public int SaveCalls
        {
            get; private set;
        }
        public string? FileName => "unused.fakedb";
        public bool SyncToDisk
        {
            get; set;
        }
        public bool IsDirty => true;
        public long LogLength => 0;
        public bool HasExternalChanges => false;
        public IDisposable AcquireWriteLock(CancellationToken cancellationToken = default) => new NoOpLease();
        public DataSet Load() => new();
        public void Persist(DataSet set, bool schemaChanged, IEnumerable<DataRow> changedRows)
        {
        }

        public void Save(DataSet set)
        {
            SaveCalls++;
            throw new IOException("Injected checkpoint failure.");
        }

        public void Dispose()
        {
        }
    }

    private sealed class FailingStore : IDatabaseStore
    {
        public bool FailNextPersist
        {
            get; set;
        }
        public string? FileName => null;
        public bool SyncToDisk
        {
            get; set;
        }
        public bool IsDirty => false;
        public long LogLength => 0;
        public bool HasExternalChanges => false;
        public IDisposable AcquireWriteLock(CancellationToken cancellationToken = default) => new NoOpLease();
        public DataSet Load() => new();

        public void Persist(DataSet set, bool schemaChanged, IEnumerable<DataRow> changedRows)
        {
            if (FailNextPersist)
            {
                FailNextPersist = false;
                throw new IOException("Injected persistence failure.");
            }
        }

        public void Save(DataSet set) => throw new NotSupportedException();
        public void Dispose()
        {
        }
    }
}
