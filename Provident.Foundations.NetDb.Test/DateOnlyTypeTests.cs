using System.Data;
using System.Globalization;
using Provident.Foundations.NetDb.Data;
using Provident.Foundations.NetDb.Storage;

namespace Provident.Foundations.NetDb.Test;

public sealed class DateOnlyTypeTests
{
    [Fact]
    public void DateColumnsSupportDefaultsUpdatesCastsAndOrdering()
    {
        using Database db = new Database();
        db.Execute("CREATE TABLE t (id INT PRIMARY KEY, day DATE DEFAULT '2024-02-29'); INSERT INTO t (id) VALUES (1); INSERT INTO t VALUES (2, '0001-01-01'), (3, '9999-12-31'), (4, NULL)");
        db.Execute("UPDATE t SET day = @value WHERE id = 2", new
        {
            value = new DateTime(2023, 5, 6, 14, 30, 0)
        });

        db.Read(() =>
        {
            DataColumn column = db.Table("t").Columns["day"]!;
            Assert.Equal(typeof(DateOnly), column.DataType);
            Assert.Equal(new DateOnly(2024, 2, 29), column.DefaultValue);
        });
        Assert.Equal(new DateOnly(2023, 5, 6), db.Scalar("SELECT day FROM t WHERE day = '2023-05-06'"));
        Assert.Equal(2, db.Scalar("SELECT COUNT(*) FROM t WHERE day >= '2024-02-29'"));
        Assert.Equal(DateOnly.MaxValue, db.Scalar("SELECT MAX(day) FROM t"));
        Assert.Equal(new DateOnly(2023, 5, 6), db.Scalar("SELECT MIN(day) FROM t"));
        Assert.Equal(new[] { new DateOnly(2023, 5, 6), new DateOnly(2024, 2, 29), DateOnly.MaxValue },
            db.Query("SELECT day FROM t WHERE day IS NOT NULL ORDER BY day").Rows.Cast<DataRow>().Select(row => (DateOnly)row[0]));
        Assert.Null(db.Scalar("SELECT day FROM t WHERE id = 4"));
        Assert.Equal(new DateOnly(2024, 2, 29), db.Scalar("SELECT CAST('2024-02-29' AS DATE)"));
        Assert.Equal(new DateTime(2024, 2, 29), db.Scalar("SELECT CAST(CAST('2024-02-29' AS DATE) AS DATETIME)"));
        Assert.Equal(new DateOnly(2024, 2, 29), db.Scalar("SELECT CAST(CAST('2024-02-29 12:34:56' AS DATETIME) AS DATE)"));
        Assert.Equal("2024-02-29", db.Scalar("SELECT CAST(CAST('2024-02-29' AS DATE) AS VARCHAR)"));
    }

    [Theory]
    [InlineData("2023-02-29")]
    [InlineData("0000-01-01")]
    [InlineData("12:34")]
    [InlineData("not-a-date")]
    public void InvalidDatesAreRejected(string value)
    {
        using Database db = new Database();
        db.Execute("CREATE TABLE t (day DATE)");
        Assert.Throws<InvalidOperationException>(() => db.Execute("INSERT INTO t VALUES (@value)", new { value }));
        Assert.Throws<InvalidOperationException>(() => db.Scalar("SELECT CAST(@value AS DATE)", new { value }));
        Assert.Equal(0, db.Scalar("SELECT COUNT(*) FROM t"));
    }

    [Fact]
    public void DateFunctionsArithmeticAndTimestampComparisonUseDateSemantics()
    {
        using Database db = new Database();
        Assert.Equal(2024, db.Scalar("SELECT YEAR(CAST('2024-02-29' AS DATE))"));
        Assert.Equal(2, db.Scalar("SELECT MONTH(CAST('2024-02-29' AS DATE))"));
        Assert.Equal(29, db.Scalar("SELECT DAY(CAST('2024-02-29' AS DATE))"));
        Assert.Equal(new DateOnly(2024, 3, 1), db.Scalar("SELECT CAST('2024-02-29' AS DATE) + 1"));
        Assert.Equal(new DateOnly(2024, 2, 28), db.Scalar("SELECT CAST('2024-02-29' AS DATE) - 1"));
        Assert.Throws<InvalidOperationException>(() => db.Scalar("SELECT CAST('2024-02-29' AS DATE) + 0.5"));
        Assert.Throws<InvalidOperationException>(() => db.Scalar("SELECT CAST('2024-02-29' AS DATE) + 1e-30"));
        Assert.Throws<InvalidOperationException>(() => db.Scalar("SELECT CAST('9999-12-31' AS DATE) + 1"));
        Assert.Equal(true, db.Scalar("SELECT CAST('2024-02-29' AS DATE) = CAST('2024-02-29' AS DATETIME)"));
        Assert.Equal(true, db.Scalar("SELECT CAST('2024-02-29 12:00:00' AS DATETIME) > CAST('2024-02-29' AS DATE)"));
    }

    [Fact]
    public void GroupingTreatsDateAndMidnightTimestampAsEqual()
    {
        using Database db = new Database();
        db.Execute("CREATE TABLE t (id INT); INSERT INTO t VALUES (1), (2)");
        Assert.Equal(1, db.Scalar("SELECT COUNT(DISTINCT CASE WHEN id = 1 THEN CAST('2024-02-29' AS DATE) ELSE CAST('2024-02-29' AS DATETIME) END) FROM t"));
    }

    [Fact]
    public void AdoNetParametersAndReaderUseDateOnly()
    {
        using Database db = new Database();
        using NetDbConnection connection = new NetDbConnection(db);
        connection.Open();
        db.Execute("CREATE TABLE t (day DATE)");
        using NetDbCommand command = new NetDbCommand("INSERT INTO t VALUES (@day)", connection);
        var parameter = command.Parameters.AddWithValue("day", new DateOnly(2024, 2, 29));
        Assert.Equal(DbType.Date, parameter.DbType);
        command.ExecuteNonQuery();
        parameter.DbType = DbType.Date;
        parameter.Value = new DateTime(2023, 5, 6, 14, 30, 0);
        command.ExecuteNonQuery();
        parameter.Value = "0001-01-01";
        command.ExecuteNonQuery();
        parameter.Value = "2023-02-29";
        Assert.Throws<InvalidOperationException>(() => command.ExecuteNonQuery());

        using NetDbCommand parameterQuery = new NetDbCommand("SELECT @day", connection);
        var queryParameter = parameterQuery.Parameters.AddWithValue("day", new DateOnly(2024, 2, 29));
        Assert.Equal(new DateOnly(2024, 2, 29), parameterQuery.ExecuteScalar());
        queryParameter.DbType = DbType.Date;
        queryParameter.Value = "2023-05-06";
        Assert.Equal(new DateOnly(2023, 5, 6), parameterQuery.ExecuteScalar());

        using NetDbCommand query = new NetDbCommand("SELECT day FROM t ORDER BY day", connection);
        using NetDbDataReader reader = query.ExecuteReader();
        Assert.Equal(typeof(DateOnly), reader.GetFieldType(0));
        Assert.True(reader.Read());
        Assert.Equal(DateOnly.MinValue, reader.GetFieldValue<DateOnly>(0));
        Assert.True(reader.Read());
        Assert.Equal(new DateOnly(2023, 5, 6), reader.GetFieldValue<DateOnly>(0));
        Assert.True(reader.Read());
        Assert.Equal(new DateOnly(2024, 2, 29), reader.GetFieldValue<DateOnly>(0));
        Assert.False(reader.Read());
    }

    [Fact]
    public void DateColumnsCanBeKeysAndCanBeAddedOrRetyped()
    {
        using Database db = new Database();
        db.Execute("CREATE TABLE t (day DATE PRIMARY KEY); INSERT INTO t VALUES ('2024-02-29'), ('2024-03-01')");
        Assert.Throws<InvalidOperationException>(() => db.Execute("INSERT INTO t VALUES ('2024-02-29')"));
        db.Execute("CREATE TABLE u (value STRING); INSERT INTO u VALUES ('2024-02-29'); ALTER TABLE u ALTER COLUMN value DATE");
        Assert.Equal(new DateOnly(2024, 2, 29), db.Scalar("SELECT value FROM u"));
        db.Execute("ALTER TABLE u ADD extra DATE DEFAULT '0001-01-01'");
        Assert.Equal(DateOnly.MinValue, db.Scalar("SELECT extra FROM u"));
    }

    [Fact]
    public void DateTextIsInvariantAcrossCultures()
    {
        CultureInfo original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ar-SA");
            using Database db = new Database();
            Assert.Equal("2024-02-29", db.Scalar("SELECT CAST(CAST('2024-02-29' AS DATE) AS VARCHAR)"));
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(3652059)]
    public void CorruptStoredDatesAreRejected(int dayNumber)
    {
        using DataTable table = new DataTable("t");
        table.Columns.Add("day", typeof(DateOnly));
        table.Rows.Add(new DateOnly(2024, 2, 29));
        using MemoryStream stream = new MemoryStream();
        using (DataTableInstanceWriter writer = new DataTableInstanceWriter(stream, leaveOpen: true))
        {
            writer.Write(table);
        }
        stream.Position = stream.Length - sizeof(int);
        using (BinaryWriter writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(dayNumber);
        }
        stream.Position = 0;
        using DataTableInstanceReader reader = new DataTableInstanceReader(stream);
        Assert.Throws<InvalidDataException>(() => reader.Read());
    }

    [Fact]
    public void CheckpointAndChangeLogPreserveDatesDefaultsAndDateTimes()
    {
        string path = Path.Combine(Path.GetTempPath(), $"netdb-date-{Guid.NewGuid():N}.fakedb");
        try
        {
            Database db = new Database(path) { CheckpointInterval = TimeSpan.Zero };
            db.Execute("CREATE TABLE t (id INT PRIMARY KEY, day DATE DEFAULT '9999-12-31', stamp DATETIME); INSERT INTO t (id, stamp) VALUES (1, '2024-02-29 12:34:56')");
            db.Checkpoint();
            db.Execute("INSERT INTO t (id, day) VALUES (2, '0001-01-01'); UPDATE t SET day = '2024-02-29' WHERE id = 1");
            db.Abandon();

            using (Database reopened = new Database(path) { CheckpointInterval = TimeSpan.Zero })
            {
                Assert.Equal(new DateOnly(2024, 2, 29), reopened.Scalar("SELECT day FROM t WHERE id = 1"));
                Assert.Equal(DateOnly.MinValue, reopened.Scalar("SELECT day FROM t WHERE id = 2"));
                Assert.Equal(new DateTime(2024, 2, 29, 12, 34, 56), reopened.Scalar("SELECT stamp FROM t WHERE id = 1"));
                Assert.Equal(DateOnly.MaxValue, reopened.Read(() => reopened.Table("t").Columns["day"]!.DefaultValue));
                Assert.Equal(typeof(DateTime), reopened.Read(() => reopened.Table("t").Columns["stamp"]!.DataType));
                reopened.Execute("INSERT INTO t (id) VALUES (3)");
                reopened.Checkpoint();
            }

            using Database again = new Database(path) { CheckpointInterval = TimeSpan.Zero };
            Assert.Equal(DateOnly.MaxValue, again.Scalar("SELECT day FROM t WHERE id = 3"));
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
