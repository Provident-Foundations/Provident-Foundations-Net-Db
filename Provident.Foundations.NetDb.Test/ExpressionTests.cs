namespace Provident.Foundations.NetDb.Test;

/// <summary>
/// SQL expressions, computed by <see cref="Database.Scalar"/> without a table.
/// </summary>
public sealed class ExpressionTests : IDisposable
{
    private readonly Database _db = new();

    public void Dispose() => _db.Dispose();

    [Theory]
    [InlineData("7 / 2", 3)]
    [InlineData("7 % 3", 1)]
    [InlineData("-(-3) + +2", 5)]
    [InlineData("2 - -1", 3)]
    [InlineData("1e3", 1000.0)]
    [InlineData("3000000000", 3000000000L)]
    [InlineData("'a' + 'b'", "ab")]
    [InlineData("'a' || 1 || NULL", null)]
    [InlineData("CONCAT('a', NULL, 2)", "a2")]
    [InlineData("UPPER('abc') + LOWER('DEF')", "ABCdef")]
    [InlineData("LEN('ab  ') + LENGTH('ab  ')", 6)]
    [InlineData("SUBSTRING('hello', 2, 3)", "ell")]
    [InlineData("SUBSTRING('hello', 0, 3)", "he")]
    [InlineData("LEFT('hello', 2) + RIGHT('hello', 2)", "helo")]
    [InlineData("REPLACE('Hello hello', 'HELLO', 'bye')", "bye bye")]
    [InlineData("CHARINDEX('L', 'hello')", 3)]
    [InlineData("TRIM('  x  ') + '|'", "x|")]
    [InlineData("COALESCE(NULL, NULL, 3)", 3)]
    [InlineData("ISNULL(NULL, 'd')", "d")]
    [InlineData("NULLIF(4, 4)", null)]
    [InlineData("NULLIF(4, 5)", 4)]
    [InlineData("ABS(-3)", 3)]
    [InlineData("ROUND(1234, -2)", 1200)]
    [InlineData("CAST('12' AS INT) + 1", 13)]
    [InlineData("CAST(2.7 AS INT)", 2)]
    [InlineData("'5'::int * 2", 10)]
    [InlineData("CONVERT(VARCHAR(3), 'abcdef')", "abc")]
    [InlineData("CAST(1 AS BIT)", true)]
    [InlineData("CAST(TRUE AS VARCHAR)", "1")]
    [InlineData("CASE 2 WHEN 1 THEN 'one' WHEN 2 THEN 'two' ELSE 'many' END", "two")]
    [InlineData("CASE WHEN NULL = NULL THEN 'same' ELSE 'unknown' END", "unknown")]
    [InlineData("CASE WHEN 1 > 2 THEN 'x' END", null)]
    [InlineData("YEAR('2024-03-05') * 100 + MONTH('2024-03-05')", 202403)]
    public void Computes(string expression, object? expected) => Assert.Equal(expected, _db.Scalar($"SELECT {expression}"));

    [Fact]
    public void Like_ManyWildcardsAgainstLongText_FinishesPromptly()
    {
        string text = new('a', 60);
        string pattern = string.Concat(Enumerable.Repeat("%a", 12)) + "%b";

        Task<object?> match = Task.Run(() => _db.Scalar($"SELECT '{text}' LIKE '{pattern}'"));

        Assert.True(match.Wait(TimeSpan.FromSeconds(10)), "LIKE did not finish within 10 seconds.");
        Assert.Equal(false, match.Result);
    }

    [Fact]
    public void Numbers_WidenAsNeeded()
    {
        Assert.Equal(2147483648L, _db.Scalar("SELECT 2147483648 - 1 + 1"));
        Assert.Equal(15m, _db.Scalar("SELECT '10' + 5"));
        Assert.Equal(3.5m, _db.Scalar("SELECT 7 / 2.0"));
        Assert.Equal(2.35m, _db.Scalar("SELECT ROUND(2.345, 2)"));
        Assert.Equal(2m, _db.Scalar("SELECT FLOOR(2.5)"));
        Assert.Equal(-2m, _db.Scalar("SELECT CEILING(-2.5)"));
    }

    [Theory]
    [InlineData("1 = 1", true)]
    [InlineData("'abc' = 'ABC'", true)]
    [InlineData("'abc' < 'ABD'", true)]
    [InlineData("'10' = 10", true)]
    [InlineData("1 = 1.0", true)]
    [InlineData("TRUE = 1", true)]
    [InlineData("1 <> NULL", null)]
    [InlineData("NULL IS NULL", true)]
    [InlineData("NOT NULL IS NOT NULL", true)]
    [InlineData("1 = 1 OR NULL = 1", true)]
    [InlineData("1 = 2 OR NULL = 1", null)]
    [InlineData("1 = 2 AND NULL = 1", false)]
    [InlineData("1 IN (2, NULL)", null)]
    [InlineData("1 IN (1, NULL)", true)]
    [InlineData("1 NOT IN (2, 3)", true)]
    [InlineData("3 BETWEEN 1 AND 3", true)]
    [InlineData("'Hello' LIKE 'h%O'", true)]
    [InlineData("'Hello' LIKE 'h_llo'", true)]
    [InlineData("'Hello' LIKE 'h_lo'", false)]
    [InlineData("'a_c' LIKE 'a!_c' ESCAPE '!'", true)]
    [InlineData("'abc' LIKE 'abc' ESCAPE '!'", true)]
    [InlineData("'axc' LIKE 'a!_c' ESCAPE '!'", false)]
    [InlineData("'abc' LIKE 'a[bx]c'", true)]
    [InlineData("'abc' LIKE 'a[^b]c'", false)]
    [InlineData("'a.c' LIKE 'a.c'", true)]
    [InlineData("'abc' LIKE 'a.c'", false)]
    [InlineData("'line1\nline2' LIKE 'line1%'", true)]
    public void Decides(string condition, bool? expected) =>
        Assert.Equal(expected, _db.Scalar($"SELECT CASE WHEN {condition} THEN TRUE WHEN NOT ({condition}) THEN FALSE END"));

    [Theory]
    [InlineData("2147483647 + 1", "overflow")]
    [InlineData("1 / 0", "divide by zero")]
    [InlineData("1.5 % 0", "divide by zero")]
    [InlineData("1e0 / 0", "divide by zero")]
    [InlineData("'abc' - 1", "cannot be converted")]
    [InlineData("'abc' < 1", "cannot be converted")]
    [InlineData("NEWID() < 1", "cannot be compared")]
    [InlineData("CAST('x' AS INT)", "cannot be converted")]
    public void Refuses(string expression, string message) =>
        Assert.Contains(message, Assert.Throws<InvalidOperationException>(() => _db.Scalar($"SELECT {expression}")).Message, StringComparison.OrdinalIgnoreCase);

    [Theory]
    [InlineData("NOPE(1)", "Unknown function NOPE with 1 argument.")]
    [InlineData("UPPER()", "Unknown function UPPER with 0 arguments.")]
    [InlineData("NOW(1)", "Unknown function NOW with 1 argument.")]
    [InlineData("(1", "Expected ')' but the statement ended.")]
    [InlineData("1 +", "Expected a value but the statement ended.")]
    [InlineData("CASE END", "Expected a value but found 'END'.")]
    [InlineData("(SELECT 1)", "Subqueries are not supported.")]
    public void RejectsBadSyntax(string expression, string message) =>
        Assert.Equal($"Line 1: {message}", Assert.Throws<FormatException>(() => _db.Scalar($"SELECT {expression}")).Message);

    [Theory]
    [InlineData("NOW()")]
    [InlineData("now()")]
    [InlineData("SYSUTCDATETIME()")]
    public void UtcTimeFunctions_ReturnCurrentUtcTime(string expression)
    {
        DateTime before = DateTime.UtcNow;
        DateTime value = Assert.IsType<DateTime>(_db.Scalar($"SELECT {expression}"));
        DateTime after = DateTime.UtcNow;

        Assert.InRange(value.Ticks, before.Ticks, after.Ticks);
    }

    [Fact]
    public void Now_InAnInsertAndQuery_UsesUtcAndIsFixedAcrossRows()
    {
        _db.Execute("CREATE TABLE t (id INT, created DATETIME)");
        DateTime before = DateTime.UtcNow;
        _db.Execute("INSERT INTO t (id, created) VALUES (1, NOW()), (2, NOW())");
        var inserted = _db.Query("SELECT created FROM t ORDER BY id").Rows;
        DateTime afterInsert = DateTime.UtcNow;
        Assert.Equal(2, inserted.Count);
        foreach (System.Data.DataRow row in inserted)
        {
            Assert.InRange(Assert.IsType<DateTime>(row[0]).Ticks, before.Ticks, afterInsert.Ticks);
        }

        _db.Execute("UPDATE t SET created = NOW()");
        var rows = _db.Query("SELECT created, NOW() AS current_time FROM t ORDER BY id").Rows;
        DateTime after = DateTime.UtcNow;

        Assert.Equal(2, rows.Count);
        DateTime stored = Assert.IsType<DateTime>(rows[0][0]);
        DateTime current = Assert.IsType<DateTime>(rows[0][1]);
        Assert.InRange(stored.Ticks, before.Ticks, after.Ticks);
        Assert.InRange(current.Ticks, before.Ticks, after.Ticks);
        Assert.Equal(stored, rows[1][0]);
        Assert.Equal(current, rows[1][1]);
    }

    [Fact]
    public void FunctionsOfTheMoment_AreFixedForAStatement()
    {
        DateTime before = DateTime.Now;
        DateTime local = Assert.IsType<DateTime>(_db.Scalar("SELECT GETDATE()"));
        DateTime after = DateTime.Now;
        Assert.InRange(local.Ticks, before.Ticks, after.Ticks);
        Assert.IsType<Guid>(_db.Scalar("SELECT NEWID()"));
        Assert.Equal(DateOnly.FromDateTime(DateTime.Today), _db.Scalar("SELECT CURRENT_DATE"));
    }
}
