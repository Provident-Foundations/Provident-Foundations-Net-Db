using System.Data;
using Provident.Foundations.NetDb.Data;

namespace Provident.Foundations.NetDb.Test;

/// <summary>
/// Many threads reading and writing at once.
/// </summary>
public class ConcurrencyTests
{
    [Fact]
    public async Task ReadersNeverSeeHalfAWrite()
    {
        using Database db = new Database();
        db.Execute("CREATE TABLE a (n INT); CREATE TABLE b (n INT)");
        const int writers = 8, writesEach = 200;
        int torn = 0, failed = 0;
        using CancellationTokenSource done = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);

        // Each write adds one row to each table, and every fifth one fails after adding them, so a
        // reader that ever sees the tables differ in size has seen part of a write.
        Task[] writing = Enumerable.Range(0, writers).Select(w => Task.Run(() =>
        {
            for (int k = 0; k < writesEach; k++)
            {
                done.Token.ThrowIfCancellationRequested();
                try
                {
                    db.Write(() =>
                    {
                        db.Table("a").Rows.Add(k);
                        db.Table("b").Rows.Add(k);
                        if (k % 5 == 0)
                        {
                            throw new TimeoutException();
                        }
                    });
                }
                catch (TimeoutException)
                {
                    Interlocked.Increment(ref failed);
                }
            }
        }, TestContext.Current.CancellationToken)).ToArray();
        Task[] reading = Enumerable.Range(0, writers).Select(_ => Task.Run(() =>
        {
            while (!done.IsCancellationRequested)
            {
                db.Read(() =>
                {
                    if (db.Table("a").Rows.Count != db.Table("b").Rows.Count)
                    {
                        Interlocked.Increment(ref torn);
                    }

                    if (db.Table("a").Rows.Cast<DataRow>().Any(r => r.RowState != DataRowState.Unchanged))
                    {
                        Interlocked.Increment(ref torn);
                    }
                });
            }
        }, TestContext.Current.CancellationToken)).ToArray();

        try
        {
            await Task.WhenAll(writing);
        }
        finally
        {
            done.Cancel();
            await Task.WhenAll(reading);
        }

        Assert.Equal(0, torn);
        Assert.Equal(writers * writesEach / 5, failed);
        int expected = writers * writesEach * 4 / 5;
        Assert.Equal(expected, db.Read(() => db.Table("a").Rows.Count));
        Assert.Equal(expected, db.Read(() => db.Table("b").Rows.Count));
    }

    [Fact]
    public async Task SchemaChangesAndReadsInterleaveSafely()
    {
        using Database db = new Database();
        db.Execute("CREATE TABLE t (id INT IDENTITY PRIMARY KEY)");
        db.Write(() =>
        {
            for (int k = 0; k < 500; k++)
            {
                db.Table("t").Rows.Add();
            }
        });

        Task altering = Task.Run(() =>
        {
            for (int k = 0; k < 50; k++)
            {
                TestContext.Current.CancellationToken.ThrowIfCancellationRequested();
                db.Execute($"ALTER TABLE t ADD c{k} INT DEFAULT {k}");
                db.Execute($"ALTER TABLE t ALTER COLUMN c{k} TYPE BIGINT");
            }
        }, TestContext.Current.CancellationToken);
        Task<long> summing = Task.Run(() =>
        {
            long sum = 0;
            while (!altering.IsCompleted && !TestContext.Current.CancellationToken.IsCancellationRequested)
            {
                sum += db.Read(() => db.Table("t").Rows.Cast<DataRow>().Sum(r => (long)(int)r["id"]));
            }

            return sum;
        }, TestContext.Current.CancellationToken);

        await Task.WhenAll(altering, summing);
        Assert.Equal(51, db.Read(() => db.Table("t").Columns.Count));
        Assert.Equal(49L, db.Read(() => db.Table("t").Rows[499]["c49"]));
    }

    [Fact]
    public async Task CancelledWriteRollsBackBeforePersistence()
    {
        using Database db = new Database();
        db.Execute("CREATE TABLE t (n INT)");
        using CancellationTokenSource cancellation = new CancellationTokenSource();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => db.WriteAsync(token =>
        {
            db.Table("t").Rows.Add(1);
            cancellation.Cancel();
            return 1;
        }, cancellation.Token));

        Assert.Equal(0, db.Scalar("SELECT COUNT(*) FROM t"));
    }

    [Fact]
    public async Task AsyncCommandCancellationPreventsWrite()
    {
        using Database db = new Database();
        db.Execute("CREATE TABLE t (n INT)");
        using NetDbConnection connection = new NetDbConnection(db);
        connection.Open();
        using NetDbCommand command = new NetDbCommand("INSERT INTO t VALUES (1)", connection);
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => command.ExecuteNonQueryAsync(cancellation.Token));
        Assert.Equal(0, db.Scalar("SELECT COUNT(*) FROM t"));
    }

    [Fact]
    public async Task SqlReadersNeverSeeHalfAnSqlWrite()
    {
        using Database db = new Database();
        db.Execute("CREATE TABLE a (n INT); CREATE TABLE b (n INT)");
        int torn = 0;
        using CancellationTokenSource done = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);

        Task[] writing = Enumerable.Range(0, 4).Select(w => Task.Run(() =>
        {
            for (int k = 0; k < 100; k++)
            {
                done.Token.ThrowIfCancellationRequested();
                db.Execute("INSERT INTO a VALUES (@k); INSERT INTO b VALUES (@k); UPDATE a SET n = n + 1 WHERE n = @k", new
                {
                    k = w * 1000 + k
                });
            }
        }, TestContext.Current.CancellationToken)).ToArray();
        Task[] reading = Enumerable.Range(0, 4).Select(_ => Task.Run(() =>
        {
            while (!done.IsCancellationRequested)
            {
                if (db.Read(() => !Equals(db.Scalar("SELECT COUNT(*) FROM a"), db.Scalar("SELECT COUNT(*) FROM b"))))
                {
                    Interlocked.Increment(ref torn);
                }
            }
        }, TestContext.Current.CancellationToken)).ToArray();

        try
        {
            await Task.WhenAll(writing);
        }
        finally
        {
            done.Cancel();
            await Task.WhenAll(reading);
        }

        Assert.Equal(0, torn);
        Assert.Equal(400, db.Scalar("SELECT COUNT(*) FROM b"));

        // Writer w inserts w * 1000 + k for k = 0..99 and adds 1 to every row holding it, which
        // includes its earlier rows, since they have climbed to the same value: each ends at w * 1000 + 100.
        Assert.Equal(100L * 1000 * (0 + 1 + 2 + 3) + 400 * 100, db.Scalar("SELECT SUM(n) FROM a"));
    }
}
