using System.Data;

namespace Provident.Foundations.NetDb.Test;

/// <summary>
/// INNER and LEFT joins in SELECT.
/// </summary>
public class JoinTests
{
    /// <summary>
    /// Makes a database with people (id, name) holding Ann, Bob and Cy with ids 1 to 3, and orders
    /// (id, person_id, total) where order 4 has no person and order 5 belongs to person 9, who does not exist.
    /// </summary>
    /// <returns>
    /// The database.
    /// </returns>
    private static Database Shop()
    {
        Database db = new Database();
        db.Execute("""
                   CREATE TABLE people (id INT PRIMARY KEY, name VARCHAR(20) NOT NULL);
                   INSERT INTO people (id, name) VALUES (1, 'Ann'), (2, 'Bob'), (3, 'Cy');
                   CREATE TABLE orders (id INT PRIMARY KEY, person_id INT NULL, total INT NOT NULL);
                   INSERT INTO orders (id, person_id, total) VALUES (1, 1, 10), (2, 1, 20), (3, 2, 5), (4, NULL, 7), (5, 9, 3)
                   """);
        return db;
    }

    /// <summary>
    /// Runs a query and lists its rows, with NULL as null.
    /// </summary>
    /// <param name="db">The database.</param>
    /// <param name="sql">The query.</param>
    /// <returns>
    /// The rows' values.
    /// </returns>
    private static object?[][] Rows(Database db, string sql) =>
        db.Query(sql).Rows.Cast<DataRow>().Select(r => r.ItemArray.Select(v => v is DBNull ? null : v).ToArray()).ToArray();

    [Fact]
    public void InnerJoin_KeepsOnlyMatchingPairs()
    {
        using Database db = Shop();
        object?[][] expected = [["Ann", 10], ["Ann", 20], ["Bob", 5]];
        Assert.Equal(expected, Rows(db, "SELECT p.name, o.total FROM people p INNER JOIN orders o ON o.person_id = p.id ORDER BY o.id"));
    }

    [Fact]
    public void JoinWithoutInnerKeyword_IsAnInnerJoin()
    {
        using Database db = Shop();
        object?[][] expected = [["Ann", 10], ["Ann", 20], ["Bob", 5]];
        Assert.Equal(expected, Rows(db, "SELECT p.name, o.total FROM people p JOIN orders o ON o.person_id = p.id ORDER BY o.id"));
    }

    [Fact]
    public void LeftJoin_KeepsUnmatchedRowsWithNulls()
    {
        using Database db = Shop();
        object?[][] expected = [["Ann", 10], ["Ann", 20], ["Bob", 5], ["Cy", null]];
        Assert.Equal(expected, Rows(db, "SELECT p.name, o.total FROM people p LEFT OUTER JOIN orders o ON o.person_id = p.id ORDER BY p.id, o.id"));
    }

    [Fact]
    public void LeftJoin_IsNullFindsTheUnmatched()
    {
        using Database db = Shop();
        object?[][] expected = [["Cy"]];
        Assert.Equal(expected, Rows(db, "SELECT p.name FROM people p LEFT JOIN orders o ON o.person_id = p.id WHERE o.id IS NULL"));
    }

    [Fact]
    public void LeftJoin_CountOfTheRightColumnSkipsNulls()
    {
        using Database db = Shop();
        object?[][] expected = [["Ann", 2], ["Bob", 1], ["Cy", 0]];
        Assert.Equal(expected, Rows(db, "SELECT p.name, COUNT(o.id) FROM people p LEFT JOIN orders o ON o.person_id = p.id GROUP BY p.name ORDER BY p.name"));
    }

    [Fact]
    public void Where_CanFilterOnBothTables()
    {
        using Database db = Shop();
        object?[][] expected = [["Ann", 10], ["Ann", 20]];
        Assert.Equal(expected, Rows(db, "SELECT p.name, o.total FROM people p INNER JOIN orders o ON o.person_id = p.id WHERE o.total > 6 AND p.name <> 'Bob' ORDER BY o.id"));
    }

    [Fact]
    public void Aggregates_OverJoinedRows()
    {
        using Database db = Shop();
        object?[][] expected = [[3, 35L]];
        Assert.Equal(expected, Rows(db, "SELECT COUNT(*), SUM(o.total) FROM people p INNER JOIN orders o ON o.person_id = p.id"));
    }

    [Fact]
    public void Star_ListsEveryColumnOfEveryTable()
    {
        using Database db = Shop();
        DataTable result = db.Query("SELECT * FROM people p INNER JOIN orders o ON o.person_id = p.id ORDER BY o.id");
        Assert.Equal(5, result.Columns.Count);
        Assert.Equal(3, result.Rows.Count);
    }

    [Fact]
    public void QualifiedStar_ListsOnlyThatTable()
    {
        using Database db = Shop();
        DataTable result = db.Query("SELECT o.* FROM people p INNER JOIN orders o ON o.person_id = p.id ORDER BY o.id");
        Assert.Equal(3, result.Columns.Count);
        Assert.Equal(3, result.Rows.Count);
    }

    [Fact]
    public void UnqualifiedColumnInTwoTables_IsAnError()
    {
        using Database db = Shop();
        Assert.Contains("is in more than one table", Assert.Throws<InvalidOperationException>(() =>
            db.Query("SELECT id FROM people p INNER JOIN orders o ON o.person_id = p.id")).Message);
    }

    [Fact]
    public void SelfJoin_WithAliases()
    {
        using Database db = Shop();
        object?[][] expected = [["Ann", "Bob"], ["Bob", "Cy"]];
        Assert.Equal(expected, Rows(db, "SELECT a.name, b.name FROM people a INNER JOIN people b ON b.id = a.id + 1 ORDER BY a.id"));
    }

    [Fact]
    public void SelfJoin_WithoutAliases_IsAnError()
    {
        using Database db = Shop();
        Assert.Contains("give each table its own alias", Assert.Throws<InvalidOperationException>(() =>
            db.Query("SELECT people.name FROM people JOIN people ON people.id = people.id")).Message);
    }

    [Fact]
    public void ThreeTables_ChainInOrder()
    {
        using Database db = Shop();
        object?[][] expected = [["Ann", 10, "Ann"], ["Ann", 20, "Ann"], ["Bob", 5, "Bob"]];
        Assert.Equal(expected, Rows(db, "SELECT p.name, o.total, q.name FROM people p INNER JOIN orders o ON o.person_id = p.id INNER JOIN people q ON q.id = p.id ORDER BY o.id"));
    }

    [Fact]
    public void OnConditionThatMatchesNothing()
    {
        using Database db = Shop();
        Assert.Empty(Rows(db, "SELECT p.name FROM people p INNER JOIN orders o ON 1 = 0"));
        Assert.Equal(3, Rows(db, "SELECT p.name FROM people p LEFT JOIN orders o ON 1 = 0").Length);
    }

    [Fact]
    public void InnerJoin_OfASubquery_JoinsItsRows()
    {
        using Database db = Shop();
        object?[][] expected = [["Ann", 20], ["Bob", 5]];
        Assert.Equal(expected, Rows(db, "SELECT p.name, o.total FROM people p INNER JOIN (SELECT person_id, total FROM orders WHERE total <> 10) o ON o.person_id = p.id ORDER BY o.person_id, o.total DESC"));
    }

    [Fact]
    public void LeftJoin_OfASubquery_KeepsUnmatchedRowsWithNulls()
    {
        using Database db = Shop();
        object?[][] expected = [["Ann", 30L], ["Bob", 5L], ["Cy", null]];
        Assert.Equal(expected, Rows(db, "SELECT p.name, t.sum_total FROM people p LEFT JOIN (SELECT person_id, SUM(total) AS sum_total FROM orders GROUP BY person_id) AS t ON t.person_id = p.id ORDER BY p.id"));
    }

    [Fact]
    public void LeftJoin_OfASubquery_WithQuotedNames()
    {
        using Database db = Shop();
        object?[][] expected = [["Ann", 20], ["Bob", 5], ["Cy", null]];
        Assert.Equal(expected, Rows(db, """
            SELECT "p"."name", "o"."total"
            FROM "people" AS "p"
            LEFT JOIN (
                SELECT "o0"."person_id", "o0"."total"
                FROM "orders" AS "o0"
                WHERE "o0"."total" <> 10 AND "o0"."id" <> 1
            ) AS "o" ON "p"."id" = "o"."person_id"
            ORDER BY "p"."id"
            """));
    }

    [Fact]
    public void From_ASubquery_IsReadLikeATable()
    {
        using Database db = Shop();
        object?[][] expected = [[1, 20], [2, 5]];
        Assert.Equal(expected, Rows(db, "SELECT s.person_id, s.total FROM (SELECT person_id, total FROM orders WHERE person_id IN (1, 2) AND total > 4) AS s WHERE s.total <> 10 ORDER BY s.person_id"));
    }

    [Fact]
    public void From_ASubquery_CanBeJoinedToATable()
    {
        using Database db = Shop();
        object?[][] expected = [["Ann", 10], ["Ann", 20], ["Bob", 5]];
        Assert.Equal(expected, Rows(db, "SELECT p.name, s.total FROM (SELECT id, person_id, total FROM orders) s INNER JOIN people p ON p.id = s.person_id ORDER BY s.id"));
    }

    [Fact]
    public void Subqueries_Nest()
    {
        using Database db = Shop();
        object?[][] expected = [[2]];
        Assert.Equal(expected, Rows(db, "SELECT COUNT(*) FROM (SELECT * FROM (SELECT id, total FROM orders WHERE total > 5) a WHERE a.total < 20) b"));
    }

    [Fact]
    public void Subquery_Star_ListsTheSubqueryColumns()
    {
        using Database db = Shop();
        DataTable result = db.Query("SELECT s.* FROM people p INNER JOIN (SELECT person_id, total FROM orders) s ON s.person_id = p.id");
        Assert.Equal(2, result.Columns.Count);
        Assert.Equal(3, result.Rows.Count);
    }

    [Fact]
    public void Subquery_OfAMissingTable_IsAnError()
    {
        using Database db = Shop();
        Assert.Throws<InvalidOperationException>(() => db.Query("SELECT * FROM (SELECT * FROM nowhere) s"));
    }

    [Fact]
    public void Subquery_WithoutAClosingParenthesis_IsAnError()
    {
        using Database db = Shop();
        Assert.Contains("Expected ')'", Assert.Throws<FormatException>(() =>
            db.Query("SELECT * FROM (SELECT id FROM people s")).Message);
    }

    [Fact]
    public void UnsupportedJoinKinds_NameTheSupportedOnes()
    {
        using Database db = Shop();
        Assert.Contains("RIGHT, FULL and CROSS joins are not supported", Assert.Throws<FormatException>(() =>
            db.Query("SELECT * FROM people CROSS JOIN orders")).Message);
        Assert.Contains("RIGHT, FULL and CROSS joins are not supported", Assert.Throws<FormatException>(() =>
            db.Query("SELECT * FROM people p FULL OUTER JOIN orders o ON o.person_id = p.id")).Message);
        Assert.Contains("Tables cannot be listed with commas", Assert.Throws<FormatException>(() =>
            db.Query("SELECT * FROM people, orders")).Message);
    }
}
