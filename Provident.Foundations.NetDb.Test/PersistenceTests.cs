using System.Data;

namespace Provident.Foundations.NetDb.Test;

/// <summary>
/// Databases kept in files: checkpoints, the change log, reopening and backups.
/// </summary>
public sealed class PersistenceTests : IDisposable
{
    private readonly string path = Path.Combine(Path.GetTempPath(), $"fakedb-test-{Guid.NewGuid():N}.fakedb");

    /// <summary>
    /// Deletes the test's files.
    /// </summary>
    public void Dispose()
    {
        foreach (string file in new[] { path, path + ".log", path + ".tmp", path + ".bak", path + ".bak.log" })
        {
            File.Delete(file);
        }
    }

    /// <summary>
    /// Opens the test's file with automatic checkpoints off, so only the test decides when the file is written.
    /// </summary>
    /// <returns>
    /// The database.
    /// </returns>
    private Database Open() => new(path) { CheckpointInterval = TimeSpan.Zero };

    /// <summary>
    /// Lists a query's rows as text.
    /// </summary>
    /// <param name="db">The database.</param>
    /// <param name="sql">The query.</param>
    /// <returns>
    /// One line per row, the values separated by spaces.
    /// </returns>
    private static List<string> Rows(Database db, string sql) =>
        db.Query(sql).Rows.Cast<DataRow>().Select(r => string.Join(" ", r.ItemArray)).ToList();

    [Fact]
    public void Backup_ToCaseVariantOfLiveFile_IsRefused()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        using (Database db = Open())
        {
            db.Execute("CREATE TABLE t (id INT); INSERT INTO t VALUES (1), (2)");
            db.Checkpoint();
            db.Execute("INSERT INTO t VALUES (3)");

            Assert.Throws<InvalidOperationException>(() => db.Backup(path.ToUpperInvariant()));
        }

        using Database reopened = Open();
        Assert.Equal(3, reopened.Scalar("SELECT COUNT(*) FROM t"));
    }

    [Fact]
    public async Task MultipleInstances_RefreshCommittedChangesAndSerializeWriters()
    {
        using Database first = Open();
        first.Execute("CREATE TABLE t (id INT PRIMARY KEY)");
        using Database second = Open();

        first.Execute("INSERT INTO t VALUES (1)");
        Assert.Equal(1, second.Scalar("SELECT COUNT(*) FROM t"));
        second.Execute("INSERT INTO t VALUES (2)");
        Assert.Equal(2, first.Scalar("SELECT COUNT(*) FROM t"));
        second.Execute("CREATE TABLE u (id INT); INSERT INTO u VALUES (1)");
        Assert.Equal(1, first.Scalar("SELECT COUNT(*) FROM u"));

        Task[] writes = Enumerable.Range(3, 20)
            .Select(id => Task.Run(() => (id % 2 == 0 ? first : second).Execute($"INSERT INTO t VALUES ({id})")))
            .ToArray();
        await Task.WhenAll(writes);

        Assert.Equal(22, first.Scalar("SELECT COUNT(*) FROM t"));
        Assert.Equal(22, second.Scalar("SELECT COUNT(*) FROM t"));
        second.Checkpoint();
        Assert.Equal(22, first.Scalar("SELECT COUNT(*) FROM t"));
    }

    [Fact]
    public void Open_TruncatedFile_ThrowsInvalidData()
    {
        using (Database db = Open())
        {
            db.Execute($"CREATE TABLE t (id INT, name VARCHAR(200)); INSERT INTO t VALUES (1, '{new string('x', 150)}'), (2, 'b')");
            db.Checkpoint();
        }

        using (FileStream file = new FileStream(path, FileMode.Open, FileAccess.Write))
        {
            file.SetLength(file.Length / 2);
        }

        Assert.Throws<InvalidDataException>(() => Open());
    }

    [Fact]
    public void Reopening_KeepsTablesKeysDefaultsIndexesAndRows()
    {
        using (Database db = Open())
        {
            db.Execute("""
                       CREATE TABLE p (id INT IDENTITY(1, 1) PRIMARY KEY, name VARCHAR(10) DEFAULT 'none');
                       CREATE TABLE c (id INT, pid INT CONSTRAINT fk REFERENCES p ON DELETE CASCADE);
                       CREATE INDEX ix_c ON c (pid, id);
                       INSERT INTO p (name) VALUES ('a'), (DEFAULT);
                       INSERT INTO c VALUES (10, 1)
                       """);
        }

        using Database loaded = Open();
        Assert.Equal(["1 a", "2 none"], Rows(loaded, "SELECT * FROM p"));
        Assert.Equal(["ix_c: pid, id"], loaded.GetIndexes("c").Select(i => $"{i.Name}: {string.Join(", ", i.Columns)}"));
        loaded.Read(() =>
        {
            Assert.Equal("none", loaded.Table("p").Columns["name"]!.DefaultValue);
            Assert.Equal(10, loaded.Table("p").Columns["name"]!.MaxLength);
            Assert.Equal(Rule.Cascade, ((ForeignKeyConstraint)loaded.Table("c").Constraints["fk"]!).DeleteRule);
        });
        loaded.Execute("INSERT INTO p (name) VALUES ('c'); DELETE FROM p WHERE id = 1");
        Assert.Equal(["2 none", "3 c"], Rows(loaded, "SELECT * FROM p"));
        Assert.Empty(Rows(loaded, "SELECT * FROM c"));
    }

    [Fact]
    public void CommittedWrites_SurviveACrash()
    {
        Database db = Open();
        db.Execute("CREATE TABLE t (id INT PRIMARY KEY, v VARCHAR(10)); CREATE TABLE n (v INT)");
        db.Execute("INSERT INTO t VALUES (1, 'one'), (2, 'two'), (3, 'three'); INSERT INTO n VALUES (5), (5), (6)");
        db.Execute("UPDATE t SET id = id + 10 WHERE id = 1; UPDATE t SET v = 'TWO' WHERE id = 2; DELETE FROM t WHERE id = 3");
        db.Execute("UPDATE n SET v = 7 WHERE v = 6; DELETE FROM n WHERE v = 5");
        db.Write(() =>
        {
            db.Table("n").Rows.Add(8);
            db.Table("t").Rows.Find(2)!["v"] = "deux";
        });
        Assert.Throws<InvalidOperationException>(() => db.Execute("INSERT INTO n VALUES (99); INSERT INTO t VALUES (2, 'dup')"));
        Assert.True(new FileInfo(path + ".log").Length > 0);
        db.Abandon();

        using Database reopened = Open();
        Assert.Equal(["2 deux", "11 one"], Rows(reopened, "SELECT * FROM t ORDER BY id"));
        Assert.Equal(["7", "8"], Rows(reopened, "SELECT v FROM n ORDER BY v"));
    }

    [Fact]
    public void RowsInTablesWithoutKeys_ReplayByValue()
    {
        Database db = Open();
        db.Execute("CREATE TABLE t (a INT, b VARCHAR(5))");
        db.Execute("INSERT INTO t VALUES (1, 'x'), (1, 'x'), (2, NULL)");
        db.Execute("UPDATE t SET a = 2 WHERE a = 1");
        db.Execute("UPDATE t SET a = 1, b = 'y' WHERE b IS NULL");
        db.Write(() => db.Table("t").Rows.Cast<DataRow>().First(r => "x".Equals(r["b"])).Delete());
        db.Execute("INSERT INTO t VALUES (3, 'x')");
        db.Abandon();

        using Database reopened = Open();
        Assert.Equal(["1 y", "2 x", "3 x"], Rows(reopened, "SELECT a, b FROM t ORDER BY a"));
    }

    [Fact]
    public void ADamagedLogTail_IsDiscarded()
    {
        Database db = Open();
        db.Execute("CREATE TABLE t (a INT)");
        db.Execute("INSERT INTO t VALUES (1)");
        db.Execute("INSERT INTO t VALUES (2)");
        db.Abandon();

        // A crash while appending the next record leaves part of it.
        long whole = new FileInfo(path + ".log").Length;
        using (FileStream log = new FileStream(path + ".log", FileMode.Append))
        {
            log.Write([40, 0, 0, 0, 1, 2, 3, 4, 5, 6]);
        }

        using (Database reopened = Open())
        {
            Assert.Equal(10, reopened.DiscardedLogTailBytes);
            Assert.Equal(whole, new FileInfo(path + ".log").Length);
            Assert.Equal(["1", "2"], Rows(reopened, "SELECT a FROM t ORDER BY a"));
            reopened.Execute("INSERT INTO t VALUES (3)");
        }

        using Database again = Open();
        Assert.Equal(["1", "2", "3"], Rows(again, "SELECT a FROM t ORDER BY a"));
    }

    [Fact]
    public void CorruptCompleteLogRecord_RejectsOpenAndPreservesLog()
    {
        Database db = Open();
        db.Execute("CREATE TABLE t (a INT)");
        db.Execute("INSERT INTO t VALUES (1)");
        long firstRecordLength = new FileInfo(path + ".log").Length;
        db.Execute("INSERT INTO t VALUES (2)");
        db.Abandon();

        using (FileStream log = new FileStream(path + ".log", FileMode.Open, FileAccess.ReadWrite))
        {
            log.Position = log.Length - 1;
            int lastByte = log.ReadByte();
            log.Position--;
            log.WriteByte((byte)(lastByte ^ 1));
        }

        long corruptLength = new FileInfo(path + ".log").Length;
        Assert.True(corruptLength > firstRecordLength);
        InvalidDataException error = Assert.Throws<InvalidDataException>(() => Open());
        Assert.Contains("checksum", error.Message);
        Assert.Equal(corruptLength, new FileInfo(path + ".log").Length);
    }

    [Fact]
    public void SchemaChanges_SaveTheFileAtOnce()
    {
        Database db = Open();
        db.Execute("CREATE TABLE t (a INT); INSERT INTO t VALUES (1)");
        Assert.True(File.Exists(path));
        Assert.Equal(0, new FileInfo(path + ".log").Length);

        db.Execute("INSERT INTO t VALUES (2)");
        Assert.True(new FileInfo(path + ".log").Length > 0);
        long oldLogLength = new FileInfo(path + ".log").Length;
        db.Execute("ALTER TABLE t ADD b INT DEFAULT 7");
        Assert.Equal(oldLogLength, new FileInfo(path + ".log").Length);
        db.Execute("INSERT INTO t VALUES (3, 8)");
        db.Abandon();

        using Database reopened = Open();
        Assert.Equal(["1 7", "2 7", "3 8"], Rows(reopened, "SELECT a, b FROM t ORDER BY a"));
    }

    [Fact]
    public void Checkpoints_EmptyTheLog()
    {
        using (Database db = Open())
        {
            db.Execute("CREATE TABLE t (a INT)");
            db.Execute("INSERT INTO t VALUES (1)");
            db.Checkpoint();
            Assert.Equal(0, new FileInfo(path + ".log").Length);

            db.CheckpointLogSize = 0;
            db.Execute("INSERT INTO t VALUES (2)");
            Assert.Equal(0, new FileInfo(path + ".log").Length);

            db.CheckpointLogSize = 1 << 20;
            db.CheckpointInterval = TimeSpan.FromMilliseconds(20);
            db.Execute("INSERT INTO t VALUES (3)");
            for (int wait = 0; wait < 500 && new FileInfo(path + ".log").Length > 0; wait++)
            {
                Thread.Sleep(10);
            }

            Assert.Equal(0, new FileInfo(path + ".log").Length);

            db.CheckpointInterval = TimeSpan.Zero;
            db.Execute("INSERT INTO t VALUES (4)");
        }
        Assert.Equal(0, new FileInfo(path + ".log").Length);

        using Database reopened = Open();
        Assert.Equal(["1", "2", "3", "4"], Rows(reopened, "SELECT a FROM t ORDER BY a"));
    }

    [Fact]
    public async Task ConcurrentWrites_AllSurviveCheckpointsAndACrash()
    {
        Database db = Open();
        db.Execute("CREATE TABLE t (w INT, k INT, PRIMARY KEY (w, k))");
        db.CheckpointLogSize = 4096;
        db.CheckpointInterval = TimeSpan.FromMilliseconds(5);
        using CancellationTokenSource done = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);

        Task[] writing = Enumerable.Range(0, 8).Select(w => Task.Run(() =>
        {
            for (int k = 0; k < 100; k++)
            {
                done.Token.ThrowIfCancellationRequested();
                db.Execute("INSERT INTO t VALUES (@w, @k); UPDATE t SET k = k + 1000 WHERE w = @w AND k = @k - 1", new
                {
                    w,
                    k
                });
            }
        }, TestContext.Current.CancellationToken)).ToArray();
        Task reading = Task.Run(() =>
        {
            while (!done.IsCancellationRequested)
            {
                db.Scalar("SELECT COUNT(*) FROM t");
            }
        }, TestContext.Current.CancellationToken);
        Task checkpointing = Task.Run(() =>
        {
            while (!done.IsCancellationRequested)
            {
                db.Checkpoint();
            }
        }, TestContext.Current.CancellationToken);

        try
        {
            await Task.WhenAll(writing).WaitAsync(TimeSpan.FromSeconds(60), TestContext.Current.CancellationToken);
        }
        finally
        {
            done.Cancel();
            await Task.WhenAll(reading, checkpointing);
        }
        db.CheckpointInterval = TimeSpan.Zero;
        db.Execute("INSERT INTO t VALUES (99, 0)");
        db.Abandon();

        using Database reopened = Open();
        Assert.Equal(801, reopened.Scalar("SELECT COUNT(*) FROM t"));
        Assert.Equal(8 * 99, reopened.Scalar("SELECT COUNT(*) FROM t WHERE k >= 1000"));
    }

    [Fact]
    public void FailedWrites_AreNotLogged()
    {
        Database db = Open();
        db.Execute("CREATE TABLE t (a INT PRIMARY KEY)");
        db.Execute("INSERT INTO t VALUES (1)");
        long length = new FileInfo(path + ".log").Length;
        Assert.Throws<InvalidOperationException>(() => db.Execute("INSERT INTO t VALUES (2); INSERT INTO t VALUES (1)"));
        Assert.Throws<TimeoutException>(() => db.Write(() =>
        {
            db.Table("t").Rows.Add(3);
            throw new TimeoutException();
        }));
        Assert.Equal(length, new FileInfo(path + ".log").Length);
        db.Abandon();

        using Database reopened = Open();
        Assert.Equal(["1"], Rows(reopened, "SELECT a FROM t"));
    }

    [Fact]
    public void Identities_ContinueAfterReopening()
    {
        Database db = Open();
        db.Execute("CREATE TABLE t (id INT IDENTITY(1, 1), v INT)");
        db.Execute("INSERT INTO t (v) VALUES (1), (2)");
        db.Abandon();

        using Database reopened = Open();
        Assert.Equal(3, reopened.Scalar("INSERT INTO t (v) OUTPUT INSERTED.id VALUES (3)"));
    }

    [Fact]
    public void AFileOpenElsewhere_CanBeReadAndWritten()
    {
        using Database first = Open();
        first.Execute("CREATE TABLE t (id INT PRIMARY KEY)");
        using Database second = Open();

        first.Execute("INSERT INTO t VALUES (1)");
        Assert.Equal(1, second.Scalar("SELECT COUNT(*) FROM t"));
        second.Execute("INSERT INTO t VALUES (2)");
        Assert.Equal(2, first.Scalar("SELECT COUNT(*) FROM t"));
    }

    [Fact]
    public void Backup_RefusesTargetOpenInAnotherInstance()
    {
        using Database target = Open();
        target.Execute("CREATE TABLE t (id INT); INSERT INTO t VALUES (1)");
        using Database source = new Database();
        source.Execute("CREATE TABLE copy (id INT); INSERT INTO copy VALUES (2)");

        Assert.Throws<IOException>(() => source.Backup(path));
        Assert.Equal(1, target.Scalar("SELECT COUNT(*) FROM t"));
    }

    [Fact]
    public void Backup_SavesACopyThatOpens()
    {
        using (Database memory = new Database())
        {
            memory.Execute("CREATE TABLE t (a INT DEFAULT 4); INSERT INTO t DEFAULT VALUES");
            Assert.Throws<InvalidOperationException>(memory.Checkpoint);
            memory.Backup(path);
        }

        using Database copy = Open();
        Assert.Equal(["4"], Rows(copy, "SELECT a FROM t"));
        Assert.Throws<InvalidOperationException>(() => copy.Backup(path));
        copy.Backup(path + ".bak");
        Assert.True(File.Exists(path + ".bak"));
    }

    [Fact]
    public void VersionOneFiles_StillOpen()
    {
        // Magic "FKDB", version 1, no tables, no foreign keys.
        File.WriteAllBytes(path, [0x46, 0x4B, 0x44, 0x42, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0]);
        using Database db = Open();
        Assert.Equal(0, db.Count);
        db.Execute("CREATE TABLE t (a INT)");
    }

    [Fact]
    public void Clear_DropsEveryTableAsOneWrite()
    {
        using Database db = new Database();
        db.Execute("CREATE TABLE p (id INT PRIMARY KEY); CREATE TABLE c (pid INT REFERENCES p)");
        Assert.Throws<TimeoutException>(() => db.Write(() =>
        {
            db.Clear();
            throw new TimeoutException();
        }));
        Assert.Equal(2, db.Count);
        db.Clear();
        Assert.Equal(0, db.Count);
    }

    [Fact]
    public void CheckpointAndBackup_RefuseToRunInsideAReadOrWrite()
    {
        using Database db = Open();
        Assert.Throws<InvalidOperationException>(() => db.Write(db.Checkpoint));
        Assert.Throws<InvalidOperationException>(() => db.Read(db.Checkpoint));
        Assert.Throws<InvalidOperationException>(() => db.Read(() => db.Backup(path + ".bak")));
        Assert.Throws<InvalidOperationException>(() => db.Read(db.Clear));
    }
}
