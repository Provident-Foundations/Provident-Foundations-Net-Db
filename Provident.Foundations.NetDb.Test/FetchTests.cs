using Provident.Foundations.NetDb.Syntax.Statements;
using System.Data;

namespace Provident.Foundations.NetDb.Test;

/// <summary>
/// The FETCH { FIRST | NEXT } n ROWS statement, which pages through the script's latest result.
/// </summary>
public class FetchTests
{
    /// <summary>
    /// Makes a database with numbers (n) holding 1 to 5.
    /// </summary>
    /// <returns>
    /// The database.
    /// </returns>
    private static Database Numbers()
    {
        Database db = new Database();
        db.Execute("""
                   CREATE TABLE numbers (n INT PRIMARY KEY);
                   INSERT INTO numbers (n) VALUES (1), (2), (3), (4), (5)
                   """);
        return db;
    }

    /// <summary>
    /// Runs a script and lists the first column of its last result.
    /// </summary>
    /// <param name="db">The database.</param>
    /// <param name="sql">The script.</param>
    /// <returns>
    /// The first column's values.
    /// </returns>
    private static List<object> Column(Database db, string sql) =>
        db.Query(sql).Rows.Cast<DataRow>().Select(r => r[0]).ToList();

    [Fact]
    public void FetchFirst_ReturnsTheFirstRowsOfThePreviousSelect()
    {
        using Database db = Numbers();

        Assert.Equal([1, 2], Column(db, "SELECT n FROM numbers ORDER BY n; FETCH FIRST 2 ROWS ONLY"));
    }

    [Fact]
    public void FetchNext_CarriesOnAfterTheRowsLastFetched()
    {
        using Database db = Numbers();

        Assert.Equal([3, 4], Column(db, "SELECT n FROM numbers ORDER BY n; FETCH FIRST 2 ROWS; FETCH NEXT 2 ROWS"));
        Assert.Equal([5], Column(db, "SELECT n FROM numbers ORDER BY n; FETCH NEXT 4 ROWS; FETCH NEXT 4 ROWS"));
    }

    [Fact]
    public void FetchNext_PastTheEnd_ReturnsNoRows()
    {
        using Database db = Numbers();

        Assert.Empty(Column(db, "SELECT n FROM numbers; FETCH NEXT 9 ROWS; FETCH NEXT 1 ROW"));
    }

    [Fact]
    public void FetchFirst_StartsAgain()
    {
        using Database db = Numbers();

        Assert.Equal([1], Column(db, "SELECT n FROM numbers ORDER BY n; FETCH NEXT 3 ROWS; FETCH FIRST 1 ROW"));
    }

    [Fact]
    public void FetchClause_WithoutOffset_LimitsTheSelect()
    {
        using Database db = Numbers();

        Assert.Equal([1, 2], Column(db, "SELECT n FROM numbers ORDER BY n FETCH FIRST 2 ROWS ONLY"));
        Assert.Equal([1, 2], Column(db, "SELECT n FROM numbers ORDER BY n FETCH NEXT 2 ROWS ONLY"));
    }

    [Fact]
    public void FetchClause_WithoutACount_FetchesOneRow()
    {
        using Database db = Numbers();

        Assert.Equal([1], Column(db, "SELECT n FROM numbers ORDER BY n FETCH FIRST ROW ONLY"));
    }

    [Fact]
    public void FetchClause_TakesAParameterAndOffset()
    {
        using Database db = Numbers();

        Assert.Equal([1, 2, 3], db.Query("SELECT n FROM numbers ORDER BY n FETCH FIRST @p ROWS ONLY", new
        {
            p = 3
        })
            .Rows.Cast<DataRow>().Select(r => r[0]));
        Assert.Equal([3, 4], db.Query("SELECT n FROM numbers ORDER BY n OFFSET @a ROWS FETCH NEXT @b ROWS ONLY", new
        {
            a = 2,
            b = 2
        })
            .Rows.Cast<DataRow>().Select(r => r[0]));
    }

    [Fact]
    public void FetchClause_ReturnsOneResultSet()
    {
        using Database db = Numbers();
        (List<DataTable> results, _) = db.Run(ScriptParser(), null);

        Assert.Single(results);

        static IReadOnlyList<SqlStatement> ScriptParser() =>
            Syntax.ScriptParser.Parse("SELECT n FROM numbers ORDER BY n FETCH FIRST 2 ROWS ONLY");
    }

    [Fact]
    public void FetchClause_WithTop_IsRejected()
    {
        using Database db = Numbers();

        Assert.ThrowsAny<Exception>(() => db.Query("SELECT TOP 2 n FROM numbers ORDER BY n FETCH FIRST 2 ROWS ONLY"));
    }

    [Fact]
    public void Fetch_WithoutAnEarlierResult_Fails()
    {
        using Database db = Numbers();

        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => db.Query("FETCH NEXT 1 ROWS"));
        Assert.Contains("FETCH needs an earlier statement", error.Message);
    }

    [Theory]
    [InlineData("SELECT n FROM numbers; FETCH LAST 1 ROWS")]
    [InlineData("SELECT n FROM numbers; FETCH NEXT many ROWS")]
    [InlineData("SELECT n FROM numbers; FETCH NEXT 1 TIMES")]
    public void Fetch_WithBadSyntax_IsRejected(string sql)
    {
        using Database db = Numbers();

        Assert.ThrowsAny<Exception>(() => db.Query(sql));
    }
}
