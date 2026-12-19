using System.Data;
using Provident.Foundations.NetDb.Storage;

namespace Provident.Foundations.NetDb.Test;

public sealed class CommitProtocolTests : IDisposable
{
    private readonly string path = Path.Combine(Path.GetTempPath(), $"netdb-commit-{Guid.NewGuid():N}.db");

    public void Dispose()
    {
        File.Delete(path);
        File.Delete(path + ".log");
        File.Delete(path + ".tmp");
    }

    [Fact]
    public void AcceptFailure_ReportsCommittedAndReopeningRecoversWrite()
    {
        Database db = new Database(path) { CheckpointInterval = TimeSpan.Zero };
        db.Execute("CREATE TABLE t (id INT)");
        db.Read(() => db.Table("t").RowChanging += FailOnAccept);

        DatabaseCommitException error = Assert.Throws<DatabaseCommitException>(() => db.Execute("INSERT INTO t VALUES (1)"));
        Assert.Equal(DatabaseCommitOutcome.Committed, error.Outcome);
        Assert.IsType<InvalidOperationException>(error.InnerException);
        Assert.Throws<InvalidOperationException>(() => db.Scalar("SELECT COUNT(*) FROM t"));
        Assert.Throws<InvalidOperationException>(() => db.Execute("INSERT INTO t VALUES (2)"));
        db.Dispose();

        using Database reopened = new Database(path) { CheckpointInterval = TimeSpan.Zero };
        Assert.Equal(1, reopened.Scalar("SELECT COUNT(*) FROM t"));
        Assert.Equal(1, reopened.Scalar("SELECT id FROM t"));
    }

    [Fact]
    public void FailedSnapshotReplacement_RollsBackSchemaAndKeepsPreviousSnapshot()
    {
        Database db = new Database(path) { CheckpointInterval = TimeSpan.Zero };
        try
        {
            db.Execute("CREATE TABLE t (id INT); INSERT INTO t VALUES (1)");
            using FileStream locked = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            Assert.Throws<UnauthorizedAccessException>(() => db.Execute("ALTER TABLE t ADD value INT"));
            db.Read(() => Assert.False(db.Table("t").Columns.Contains("value")));
        }
        finally
        {
            db.Abandon();
        }

        using Database reopened = new Database(path) { CheckpointInterval = TimeSpan.Zero };
        Assert.Equal(1, reopened.Scalar("SELECT id FROM t"));
        reopened.Read(() => Assert.False(reopened.Table("t").Columns.Contains("value")));
    }

    [Fact]
    public void FailedAutomaticCheckpoint_IsVisibleAndWriteRemainsCommitted()
    {
        Database db = new Database(path) { CheckpointInterval = TimeSpan.Zero };
        try
        {
            db.Execute("CREATE TABLE t (id INT)");
            db.CheckpointLogSize = 0;
            using (FileStream locked = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                db.Execute("INSERT INTO t VALUES (1)");
                Assert.IsType<UnauthorizedAccessException>(db.LastCheckpointException);
                Assert.Equal(1, db.Scalar("SELECT id FROM t"));
            }
            db.Execute("INSERT INTO t VALUES (2)");
            Assert.IsType<UnauthorizedAccessException>(db.LastCheckpointException);
        }
        finally
        {
            db.Abandon();
        }

        using Database reopened = new Database(path) { CheckpointInterval = TimeSpan.Zero };
        Assert.Equal(2, reopened.Scalar("SELECT COUNT(*) FROM t"));
    }

    [Fact]
    public void FailedFinalCheckpoint_ThrowsAndStillReleasesTheLog()
    {
        Database db = new Database(path) { CheckpointInterval = TimeSpan.Zero };
        db.Execute("CREATE TABLE t (id INT)");
        db.Execute("INSERT INTO t VALUES (1)");

        using (FileStream locked = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            Assert.Throws<UnauthorizedAccessException>(() => db.Dispose());
            Assert.IsType<UnauthorizedAccessException>(db.LastCheckpointException);
        }

        using Database reopened = new Database(path) { CheckpointInterval = TimeSpan.Zero };
        Assert.Equal(1, reopened.Scalar("SELECT id FROM t"));
    }

    [Fact]
    public void FailedLogReset_ReportsAutomaticCheckpointAndRequiresReopen()
    {
        FaultingFileStream stream = new FaultingFileStream(path + ".log");
        Database db = new Database(new FileDatabaseStore(path, new ChangeLog(stream)));
        db.Execute("CREATE TABLE t (id INT)");
        db.CheckpointLogSize = 0;
        stream.FailNextSetLengthAfterTruncation = true;

        db.Execute("INSERT INTO t VALUES (1)");

        Assert.IsType<StorageStateException>(db.LastCheckpointException);
        Assert.Throws<InvalidOperationException>(() => db.Execute("INSERT INTO t VALUES (2)"));
        db.Dispose();
        using Database reopened = new Database(path) { CheckpointInterval = TimeSpan.Zero };
        Assert.Equal(1, reopened.Scalar("SELECT COUNT(*) FROM t"));
        Assert.Equal(1, reopened.Scalar("SELECT id FROM t"));
    }

    [Fact]
    public void FailedAppendWithSuccessfulCleanup_RollsBackAndAllowsAnotherWrite()
    {
        FaultingFileStream stream = new FaultingFileStream(path + ".log");
        Database db = new Database(new FileDatabaseStore(path, new ChangeLog(stream)));
        db.Execute("CREATE TABLE t (id INT)");
        stream.FailPayloadWrite = true;

        Assert.Throws<IOException>(() => db.Execute("INSERT INTO t VALUES (1)"));
        Assert.Equal(0, db.Scalar("SELECT COUNT(*) FROM t"));
        db.Execute("INSERT INTO t VALUES (2)");
        db.Abandon();

        using Database reopened = new Database(path) { CheckpointInterval = TimeSpan.Zero };
        Assert.Equal(2, reopened.Scalar("SELECT id FROM t"));
        Assert.Equal(1, reopened.Scalar("SELECT COUNT(*) FROM t"));
    }

    [Fact]
    public void FailedAppendCleanup_ReportsUnknownAndDoesNotOverwritePossibleCommit()
    {
        FaultingFileStream stream = new FaultingFileStream(path + ".log");
        Database db = new Database(new FileDatabaseStore(path, new ChangeLog(stream)));
        db.Execute("CREATE TABLE t (id INT)");
        stream.FailPayloadWrite = true;
        stream.FailSetLength = true;

        DatabaseCommitException error = Assert.Throws<DatabaseCommitException>(() => db.Execute("INSERT INTO t VALUES (1)"));

        Assert.Equal(DatabaseCommitOutcome.Unknown, error.Outcome);
        Assert.Throws<InvalidOperationException>(() => db.Execute("INSERT INTO t VALUES (2)"));
        db.Dispose();
        using Database reopened = new Database(path) { CheckpointInterval = TimeSpan.Zero };
        Assert.Equal(1, reopened.Scalar("SELECT COUNT(*) FROM t"));
        Assert.Equal(1, reopened.Scalar("SELECT id FROM t"));
    }

    [Fact]
    public void FailedAppendCleanupAndRollback_StillReportsUnknownOutcome()
    {
        FaultingFileStream stream = new FaultingFileStream(path + ".log");
        Database db = new Database(new FileDatabaseStore(path, new ChangeLog(stream)));
        db.Execute("CREATE TABLE t (id INT)");
        db.Read(() => db.Table("t").RowChanging += FailOnRollback);
        stream.FailPayloadWrite = true;
        stream.FailSetLength = true;

        DatabaseCommitException error = Assert.Throws<DatabaseCommitException>(() => db.Execute("INSERT INTO t VALUES (1)"));
        Assert.Equal(DatabaseCommitOutcome.Unknown, error.Outcome);
        Assert.IsType<AggregateException>(error.InnerException);
        Assert.Throws<InvalidOperationException>(() => db.Scalar("SELECT COUNT(*) FROM t"));
        db.Dispose();

        using Database reopened = new Database(path) { CheckpointInterval = TimeSpan.Zero };
        Assert.Equal(1, reopened.Scalar("SELECT id FROM t"));
    }

    private static void FailOnAccept(object? sender, DataRowChangeEventArgs e)
    {
        if (e.Action == DataRowAction.Commit)
        {
            throw new InvalidOperationException("Injected accept failure.");
        }
    }

    private static void FailOnRollback(object? sender, DataRowChangeEventArgs e)
    {
        if (e.Action == DataRowAction.Rollback)
        {
            throw new InvalidOperationException("Injected rollback failure.");
        }
    }

    private sealed class FaultingFileStream(string fileName)
        : FileStream(fileName, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None)
    {
        private int writes;
        public bool FailPayloadWrite
        {
            get; set;
        }
        public bool FailSetLength
        {
            get; set;
        }
        public bool FailNextSetLengthAfterTruncation
        {
            get; set;
        }

        public override void Write(ReadOnlySpan<byte> buffer)
        {
            base.Write(buffer);
            if (FailPayloadWrite && ++writes == 2)
            {
                throw new IOException("Injected append failure after writing the record.");
            }
        }

        public override void SetLength(long value)
        {
            if (FailSetLength)
            {
                throw new IOException("Injected cleanup failure.");
            }

            base.SetLength(value);
            if (FailNextSetLengthAfterTruncation)
            {
                FailNextSetLengthAfterTruncation = false;
                throw new IOException("Injected reset failure after truncation.");
            }
        }
    }
}
