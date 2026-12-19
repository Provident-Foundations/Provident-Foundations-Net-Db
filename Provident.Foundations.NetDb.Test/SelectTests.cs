using System.Data;

namespace Provident.Foundations.NetDb.Test;

/// <summary>
/// <see cref="Database.Query"/> and <see cref="Database.Scalar"/> with SELECT.
/// </summary>
public class SelectTests
{
    /// <summary>
    /// Makes a database with people (id, name, age, city) holding Ann 30 Leeds, bob 25 York,
    /// Cy NULL Leeds and Di 41 NULL, with ids 1 to 4.
    /// </summary>
    /// <returns>
    /// The database.
    /// </returns>
    private static Database People()
    {
        Database db = new Database();
        db.Execute("""
                   CREATE TABLE people (id INT IDENTITY(1, 1) PRIMARY KEY, name VARCHAR(20) NOT NULL, age INT NULL, city VARCHAR(20));
                   INSERT INTO people (name, age, city) VALUES ('Ann', 30, 'Leeds'), ('bob', 25, 'York'), ('Cy', NULL, 'Leeds'), ('Di', 41, NULL)
                   """);
        return db;
    }

    /// <summary>
    /// Runs a query and lists the first column.
    /// </summary>
    /// <param name="db">The database.</param>
    /// <param name="sql">The query.</param>
    /// <param name="parameters">The parameters, if any.</param>
    /// <returns>
    /// The first column's values, NULL as null.
    /// </returns>
    private static List<object?> Column(Database db, string sql, object? parameters = null) =>
        db.Query(sql, parameters).Rows.Cast<DataRow>().Select(r => r[0] is DBNull ? null : r[0]).ToList();

    [Fact]
    public void Star_ReturnsEveryColumnWithItsType()
    {
        using Database db = People();
        DataTable result = db.Query("SELECT * FROM people WHERE id = 1");

        Assert.Equal(["id", "name", "age", "city"], result.Columns.Cast<DataColumn>().Select(c => c.ColumnName));
        Assert.Equal([typeof(int), typeof(string), typeof(int), typeof(string)], result.Columns.Cast<DataColumn>().Select(c => c.DataType));
        Assert.Equal([1, "Ann", 30, "Leeds"], result.Rows[0].ItemArray);
    }

    [Fact]
    public void Result_BelongsToTheCaller()
    {
        using Database db = People();
        DataTable result = db.Query("SELECT p.* FROM people AS p");
        result.Rows[0]["name"] = "changed";
        result.Rows.Add(9, "new", 1, "x");

        Assert.Equal("Ann", db.Scalar("SELECT name FROM people WHERE id = 1"));
        Assert.Equal(4, db.Scalar("SELECT COUNT(*) FROM people"));
    }

    [Fact]
    public void Where_UsesThreeValuedLogic()
    {
        using Database db = People();
        Assert.Equal(["Ann", "Di"], Column(db, "SELECT name FROM people WHERE age > 26"));
        Assert.Equal(["bob"], Column(db, "SELECT name FROM people WHERE NOT (age > 26)"));
        Assert.Empty(Column(db, "SELECT name FROM people WHERE age = NULL"));
        Assert.Equal(["Cy"], Column(db, "SELECT name FROM people WHERE age IS NULL"));
        Assert.Equal(["Ann", "bob", "Di"], Column(db, "SELECT name FROM people WHERE age IS NOT NULL"));
    }

    [Fact]
    public void Where_HandlesTextLikeInAndBetween()
    {
        using Database db = People();
        Assert.Equal(["bob"], Column(db, "SELECT name FROM people WHERE name = 'BOB'"));
        Assert.Equal(["Ann", "Cy"], Column(db, "SELECT name FROM people WHERE city LIKE 'l%s'"));
        Assert.Equal(["bob", "Di"], Column(db, "SELECT name FROM people WHERE name NOT LIKE '_[ny]%'"));
        Assert.Equal(["Ann", "Di"], Column(db, "SELECT name FROM people WHERE id IN (1, 4, 99)"));
        Assert.Equal(["Ann", "bob"], Column(db, "SELECT name FROM people WHERE age BETWEEN 25 AND 30"));
        Assert.Equal(["Di"], Column(db, "SELECT name FROM people WHERE age NOT BETWEEN 25 AND 30"));
    }

    [Fact]
    public void OrderBy_SortsNullsFirstAscending()
    {
        using Database db = People();
        Assert.Equal(["Cy", "bob", "Ann", "Di"], Column(db, "SELECT name FROM people ORDER BY age"));
        Assert.Equal(["Di", "Ann", "bob", "Cy"], Column(db, "SELECT name FROM people ORDER BY age DESC"));
        Assert.Equal(["bob", "Ann", "Di", "Cy"], Column(db, "SELECT name FROM people ORDER BY age NULLS LAST"));
        Assert.Equal(["Ann", "bob", "Cy", "Di"], Column(db, "SELECT name FROM people ORDER BY name"));
    }

    [Fact]
    public void OrderBy_AcceptsAliasesPositionsAndExpressions()
    {
        using Database db = People();
        Assert.Equal(["Di", "Ann", "bob"], Column(db, "SELECT name, age * 2 AS twice FROM people WHERE age IS NOT NULL ORDER BY twice DESC"));
        Assert.Equal(["Di", "Ann", "bob"], Column(db, "SELECT name, age FROM people WHERE age IS NOT NULL ORDER BY 2 DESC"));
        Assert.Equal(["Ann", "Cy", "bob", "Di"], Column(db, "SELECT name FROM people ORDER BY CASE WHEN city = 'Leeds' THEN 0 ELSE 1 END, id"));
        Assert.Equal(["bob", "Ann", "Cy", "Di"], Column(db, "SELECT name FROM people ORDER BY city DESC, name"));
        Assert.Equal([3, 1, 2, 4], Column(db, "SELECT id FROM people ORDER BY city NULLS LAST, name DESC"));
    }

    [Fact]
    public void GroupBy_AggregatesEachGroup()
    {
        using Database db = People();
        DataTable result = db.Query("SELECT city, COUNT(*) AS n, COUNT(age) AS aged, SUM(age) AS total, MAX(name) FROM people GROUP BY city ORDER BY city");

        Assert.Equal(["city", "n", "aged", "total", "Column5"], result.Columns.Cast<DataColumn>().Select(c => c.ColumnName));
        Assert.Equal([DBNull.Value, 1, 1, 41L, "Di"], result.Rows[0].ItemArray);
        Assert.Equal(["Leeds", 2, 1, 30L, "Cy"], result.Rows[1].ItemArray);
        Assert.Equal(["York", 1, 1, 25L, "bob"], result.Rows[2].ItemArray);
        Assert.Equal(["Leeds"], Column(db, "SELECT city FROM people GROUP BY city HAVING COUNT(*) > 1"));
    }

    [Fact]
    public void Aggregates_WithoutGroupBy_GiveOneRowEvenWhenNothingMatches()
    {
        using Database db = People();
        Assert.Equal(32m, db.Scalar("SELECT AVG(age) FROM people"));
        Assert.Equal(2, db.Scalar("SELECT COUNT(DISTINCT city) FROM people"));
        DataTable none = db.Query("SELECT COUNT(*), SUM(age), MIN(name) FROM people WHERE id > 10");
        Assert.Equal([0, DBNull.Value, DBNull.Value], none.Rows[0].ItemArray);
    }

    [Fact]
    public void Distinct_IgnoresCaseLikeTheKeys()
    {
        using Database db = People();
        db.Execute("INSERT INTO people (name, city) VALUES ('Ed', 'LEEDS')");
        Assert.Equal([null, "Leeds", "York"], Column(db, "SELECT DISTINCT city FROM people ORDER BY city"));
    }

    [Fact]
    public void TopLimitAndOffset_PageTheRows()
    {
        using Database db = People();
        Assert.Equal(["Ann", "bob"], Column(db, "SELECT TOP 2 name FROM people ORDER BY id"));
        Assert.Equal(["Ann"], Column(db, "SELECT TOP (@n) name FROM people ORDER BY id", new
        {
            n = 1
        }));
        Assert.Equal(["bob", "Cy"], Column(db, "SELECT name FROM people ORDER BY id LIMIT 2 OFFSET 1"));
        Assert.Equal(["Cy", "Di"], Column(db, "SELECT name FROM people ORDER BY id OFFSET 2 ROWS FETCH NEXT 5 ROWS ONLY"));
    }

    [Fact]
    public void Parameters_ComeFromObjectsOrDictionaries()
    {
        using Database db = People();
        Assert.Equal(["Ann", "Di"], Column(db, "SELECT name FROM people WHERE age >= @min", new
        {
            min = 30
        }));
        Assert.Equal(["Cy"], Column(db, "SELECT name FROM people WHERE city = :city AND age IS NULL",
            new Dictionary<string, object?> { ["@CITY"] = "leeds" }));
        Assert.Empty(Column(db, "SELECT name FROM people WHERE age = @age", new
        {
            age = (int?)null
        }));
        Assert.Contains("Parameter @nope has no value", Assert.Throws<InvalidOperationException>(() => db.Query("SELECT @nope")).Message);
    }

    [Fact]
    public void WithoutFrom_ComputesOneRow()
    {
        using Database db = new Database();
        DataTable result = db.Query("SELECT 1 + 2 * 3 AS n, 'a' || 'b', NULL");
        Assert.Equal([7, "ab", DBNull.Value], result.Rows[0].ItemArray);
        Assert.Equal(typeof(object), result.Columns[2].DataType);
        Assert.Empty(db.Query("SELECT 1 WHERE 1 = 0").Rows);
    }

    [Fact]
    public void Query_OfOnlySelects_RunsUnderTheReadLock()
    {
        using Database db = People();
        Assert.Equal(4, db.Read(() => db.Scalar("SELECT COUNT(*) FROM people")));
        Assert.Contains("Cannot write inside Database.Read",
            Assert.Throws<InvalidOperationException>(() => db.Read(() => db.Query("SELECT 1; DELETE FROM people"))).Message);
        Assert.Equal(4, db.Scalar("SELECT COUNT(*) FROM people"));
    }

    [Fact]
    public void Query_ReturnsTheLastResult()
    {
        using Database db = People();
        Assert.Equal("Di", db.Scalar("SELECT name FROM people WHERE id = 1; SELECT name FROM people WHERE id = 4"));
        Assert.Empty(db.Query("DELETE FROM people WHERE id = 4").Columns);
        Assert.Equal(3, db.Scalar("SELECT COUNT(*) FROM people"));
    }

    [Fact]
    public void Mistakes_NameTheLine()
    {
        using Database db = People();
        Assert.Equal("Line 2: Column 'nope' does not exist in table 'people'.",
            Assert.Throws<InvalidOperationException>(() => db.Query("SELECT 1;\nSELECT nope FROM people")).Message);
        Assert.Contains("Unknown table 'q'", Assert.Throws<InvalidOperationException>(() => db.Query("SELECT q.name FROM people p")).Message);
        Assert.Contains("RIGHT, FULL and CROSS joins are not supported", Assert.Throws<FormatException>(() => db.Query("SELECT * FROM people a RIGHT JOIN people b ON a.id = b.id")).Message);
        Assert.Contains("COUNT cannot be used here", Assert.Throws<FormatException>(() => db.Query("SELECT name FROM people WHERE COUNT(*) > 1")).Message);
        Assert.Contains("Expected ',' or FROM", Assert.Throws<FormatException>(() => db.Query("SELECT name age city FROM people")).Message);
        Assert.Contains("Expected true or false", Assert.Throws<InvalidOperationException>(() => db.Query("SELECT name FROM people WHERE age")).Message);
    }
}
