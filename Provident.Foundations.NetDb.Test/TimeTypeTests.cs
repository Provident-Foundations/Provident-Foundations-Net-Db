using System.Data;
using System.Globalization;
using Provident.Foundations.Common;
using Provident.Foundations.NetDb.Data;
using Provident.Foundations.NetDb.Storage;

namespace Provident.Foundations.NetDb.Test;

public sealed class TimeTypeTests
{
    [Fact]
    public void TimeColumnsSupportDefaultsComparisonsCastsAndOrdering()
    {
        using Database db = new Database();
        db.Execute("CREATE TABLE t (id INT PRIMARY KEY, at TIME DEFAULT '12:34:56'); INSERT INTO t (id) VALUES (1); INSERT INTO t VALUES (2, '00:00:00'), (3, '23:59:59'), (4, NULL)");
        db.Execute("UPDATE t SET at = @time WHERE id = 2", new
        {
            time = new Time(8, 9, 10)
        });

        db.Read(() =>
        {
            DataColumn column = db.Table("t").Columns["at"]!;
            Assert.Equal(typeof(Time), column.DataType);
            Assert.Equal(new Time(12, 34, 56), column.DefaultValue);
        });
        Assert.Equal(new Time(8, 9, 10), db.Scalar("SELECT at FROM t WHERE at = '08:09:10'"));
        Assert.Equal(2, db.Scalar("SELECT COUNT(*) FROM t WHERE at >= '12:34:56'"));
        Assert.Equal(new Time(23, 59, 59), db.Scalar("SELECT MAX(at) FROM t"));
        Assert.Equal(new Time(8, 9, 10), db.Scalar("SELECT CAST('08:09:10' AS TIME)"));
        Assert.Equal("08:09:10", db.Scalar("SELECT CAST(CAST('08:09:10' AS TIME) AS VARCHAR)"));
        Assert.Equal(new[] { new Time(8, 9, 10), new Time(12, 34, 56), new Time(23, 59, 59) },
            db.Query("SELECT at FROM t WHERE at IS NOT NULL ORDER BY at").Rows.Cast<DataRow>().Select(row => (Time)row[0]));
    }

    [Theory]
    [InlineData("24:00:00")]
    [InlineData("12:60:00")]
    [InlineData("12:00:60")]
    [InlineData("12:00:00.001")]
    [InlineData("not-a-time")]
    public void InvalidTimesAreRejected(string value)
    {
        using Database db = new Database();
        db.Execute("CREATE TABLE t (at TIME)");
        Assert.Throws<InvalidOperationException>(() => db.Execute("INSERT INTO t VALUES (@value)", new { value }));
        Assert.Throws<InvalidOperationException>(() => db.Scalar("SELECT CAST(@value AS TIME)", new { value }));
        Assert.Equal(0, db.Scalar("SELECT COUNT(*) FROM t"));
    }

    [Fact]
    public void TimeDeclarationRejectsUnsupportedPrecisionAndZone()
    {
        using Database db = new Database();
        db.Execute("CREATE TABLE t (a TIME(0), b TIME WITHOUT TIME ZONE)");
        Assert.Throws<FormatException>(() => db.Execute("CREATE TABLE bad (a TIME(3))"));
        Assert.Throws<FormatException>(() => db.Execute("CREATE TABLE bad (a TIME WITH TIME ZONE)"));
        Assert.Throws<FormatException>(() => db.Execute("CREATE TABLE bad (a TIME DEFAULT '25:00')"));
    }

    [Fact]
    public void AdoNetParametersAndReaderUseTimeValues()
    {
        using Database db = new Database();
        using NetDbConnection connection = new NetDbConnection(db);
        connection.Open();
        db.Execute("CREATE TABLE t (at TIME)");
        using NetDbCommand command = new NetDbCommand("INSERT INTO t VALUES (@at)", connection);
        var parameter = command.Parameters.AddWithValue("at", new Time(12, 1, 2));
        Assert.Equal(DbType.Time, parameter.DbType);
        command.ExecuteNonQuery();
        parameter.DbType = DbType.Time;
        parameter.Value = new TimeSpan(23, 59, 59);
        command.ExecuteNonQuery();
        parameter.Value = new TimeOnly(1, 2, 3);
        command.ExecuteNonQuery();
        parameter.Value = TimeSpan.FromMilliseconds(1);
        Assert.Throws<InvalidOperationException>(() => command.ExecuteNonQuery());

        using NetDbCommand query = new NetDbCommand("SELECT at FROM t ORDER BY at", connection);
        using NetDbDataReader reader = query.ExecuteReader();
        Assert.Equal(typeof(Time), reader.GetFieldType(0));
        Assert.True(reader.Read());
        Assert.Equal(new Time(1, 2, 3), reader.GetFieldValue<Time>(0));
        Assert.True(reader.Read());
        Assert.Equal(new Time(12, 1, 2), reader.GetFieldValue<Time>(0));
        Assert.True(reader.Read());
        Assert.Equal(new Time(23, 59, 59), reader.GetFieldValue<Time>(0));
        Assert.False(reader.Read());
    }

    [Fact]
    public void TimeColumnsCanBeKeysAndCanBeAddedOrRetyped()
    {
        using Database db = new Database();
        db.Execute("CREATE TABLE t (at TIME PRIMARY KEY); INSERT INTO t VALUES ('08:00'), ('09:00')");
        Assert.Throws<InvalidOperationException>(() => db.Execute("INSERT INTO t VALUES ('08:00:00')"));
        Assert.Equal(new Time(9, 0), db.Scalar("SELECT at FROM t WHERE at = '09:00'"));
        db.Execute("CREATE TABLE u (value STRING); INSERT INTO u VALUES ('10:11:12'); ALTER TABLE u ALTER COLUMN value TIME");
        Assert.Equal(new Time(10, 11, 12), db.Scalar("SELECT value FROM u"));
        db.Execute("ALTER TABLE u ADD extra TIME DEFAULT '01:02:03'");
        Assert.Equal(new Time(1, 2, 3), db.Scalar("SELECT extra FROM u"));
    }

    [Fact]
    public void TimeTextIsInvariantAcrossCultures()
    {
        CultureInfo original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            using Database db = new Database();
            Assert.Equal("04:05:06", db.Scalar("SELECT CAST(CAST('04:05:06' AS TIME) AS VARCHAR)"));
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(86400)]
    public void CorruptStoredTimesAreRejected(int seconds)
    {
        using DataTable table = new DataTable("t");
        table.Columns.Add("at", typeof(Time));
        table.Rows.Add(new Time(1, 2, 3));
        using MemoryStream stream = new MemoryStream();
        using (DataTableInstanceWriter writer = new DataTableInstanceWriter(stream, leaveOpen: true))
        {
            writer.Write(table);
        }

        stream.Position = stream.Length - sizeof(int);
        using (BinaryWriter writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(seconds);
        }
        stream.Position = 0;
        using DataTableInstanceReader reader = new DataTableInstanceReader(stream);
        Assert.Throws<InvalidDataException>(() => reader.Read());
    }

    [Fact]
    public void CheckpointAndChangeLogPreserveTimesAndDefaults()
    {
        string path = Path.Combine(Path.GetTempPath(), $"netdb-time-{Guid.NewGuid():N}.fakedb");
        try
        {
            Database db = new Database(path) { CheckpointInterval = TimeSpan.Zero };
            db.Execute("CREATE TABLE t (id INT PRIMARY KEY, at TIME DEFAULT '23:59:59'); INSERT INTO t (id) VALUES (1)");
            db.Checkpoint();
            db.Execute("INSERT INTO t VALUES (2, '00:00:00'); UPDATE t SET at = '12:00:01' WHERE id = 1");
            db.Abandon();

            using (Database reopened = new Database(path) { CheckpointInterval = TimeSpan.Zero })
            {
                Assert.Equal(new Time(12, 0, 1), reopened.Scalar("SELECT at FROM t WHERE id = 1"));
                Assert.Equal(Time.MinValue, reopened.Scalar("SELECT at FROM t WHERE id = 2"));
                Assert.Equal(Time.MaxValue, reopened.Read(() => reopened.Table("t").Columns["at"]!.DefaultValue));
                reopened.Execute("INSERT INTO t (id) VALUES (3)");
                reopened.Checkpoint();
            }

            using Database again = new Database(path) { CheckpointInterval = TimeSpan.Zero };
            Assert.Equal(Time.MaxValue, again.Scalar("SELECT at FROM t WHERE id = 3"));
        }
        finally
        {
            foreach (string file in new[] { path, path + ".log", path + ".tmp", path + ".bak" })
            {
                File.Delete(file);
            }
        }
    }
}
