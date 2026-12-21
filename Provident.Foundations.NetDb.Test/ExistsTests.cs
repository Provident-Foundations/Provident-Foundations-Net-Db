using System.Data;

namespace Provident.Foundations.NetDb.Test;

/// <summary>
/// EXISTS ( SELECT ... ) in expressions.
/// </summary>
public class ExistsTests
{
    /// <summary>
    /// Makes a database with people (id, name, deleted) holding Ann, Bob and Cy with ids 1 to 3, Cy deleted,
    /// and orders (id, person_id, total) holding orders 1 and 2 of Ann and 3 of Bob.
    /// </summary>
    /// <returns>
    /// The database.
    /// </returns>
    private static Database Shop()
    {
        Database db = new Database();
        db.Execute("""
                   CREATE TABLE people (id INT PRIMARY KEY, name VARCHAR(20) NOT NULL, deleted BOOLEAN NOT NULL);
                   INSERT INTO people (id, name, deleted) VALUES (1, 'Ann', FALSE), (2, 'Bob', FALSE), (3, 'Cy', TRUE);
                   CREATE TABLE orders (id INT PRIMARY KEY, person_id INT NULL, total INT NOT NULL);
                   INSERT INTO orders (id, person_id, total) VALUES (1, 1, 10), (2, 1, 20), (3, 2, 5)
                   """);
        return db;
    }

    private static object?[] Column(DataTable table) => table.Rows.Cast<DataRow>().Select(r => r[0] is DBNull ? null : r[0]).ToArray();

    [Theory]
    [InlineData(1, true)]
    [InlineData(3, false)]
    [InlineData(4, false)]
    public void SelectExists_WithAParameter_TellsWhetherARowMatches(int id, bool expected)
    {
        using Database db = Shop();
        Assert.Equal(expected, db.Scalar("""
            SELECT EXISTS (
                SELECT 1
                FROM "people" AS "p"
                WHERE NOT ("p"."deleted") AND "p"."id" = @personId)
            """, new { personId = id }));
    }

    [Fact]
    public void SelectExists_OfNoRows_IsFalse()
    {
        using Database db = Shop();
        Assert.Equal(false, db.Scalar("SELECT EXISTS (SELECT 1 FROM orders WHERE total > 100)"));
    }

    [Fact]
    public void NotExists_IsTheOpposite()
    {
        using Database db = Shop();
        Assert.Equal(true, db.Scalar("SELECT NOT EXISTS (SELECT 1 FROM orders WHERE total > 100)"));
        Assert.Equal(false, db.Scalar("SELECT NOT EXISTS (SELECT 1 FROM orders)"));
    }

    [Fact]
    public void Where_Exists_WithoutCorrelation_KeepsOrDropsEveryRow()
    {
        using Database db = Shop();
        Assert.Equal(new object?[] { 1, 2, 3 }, Column(db.Query("SELECT id FROM people WHERE EXISTS (SELECT 1 FROM orders) ORDER BY id")));
        Assert.Empty(db.Query("SELECT id FROM people WHERE EXISTS (SELECT 1 FROM orders WHERE total > 100)").Rows);
    }

    [Fact]
    public void Where_Exists_CorrelatedWithTheOuterRow()
    {
        using Database db = Shop();
        Assert.Equal(
            new object?[] { "Ann", "Bob" },
            Column(db.Query("SELECT name FROM people p WHERE EXISTS (SELECT 1 FROM orders o WHERE o.person_id = p.id) ORDER BY p.id")));
    }

    [Fact]
    public void Where_NotExists_CorrelatedWithTheOuterRow()
    {
        using Database db = Shop();
        Assert.Equal(
            new object?[] { "Cy" },
            Column(db.Query("SELECT name FROM people p WHERE NOT EXISTS (SELECT 1 FROM orders o WHERE o.person_id = p.id) ORDER BY p.id")));
    }

    [Fact]
    public void Exists_CorrelatedByTableNameWithoutAnAlias()
    {
        using Database db = Shop();
        Assert.Equal(
            new object?[] { "Ann", "Bob" },
            Column(db.Query("SELECT name FROM people WHERE EXISTS (SELECT 1 FROM orders WHERE orders.person_id = people.id) ORDER BY id")));
    }

    [Fact]
    public void Exists_ReadsTheOuterColumnInItsSelectList()
    {
        using Database db = Shop();
        Assert.Equal(
            new object?[] { 1, 2 },
            Column(db.Query("SELECT id FROM people p WHERE EXISTS (SELECT p.id FROM orders o WHERE o.person_id = p.id) ORDER BY id")));
    }

    [Fact]
    public void Exists_InTheSelectList_IsEvaluatedPerRow()
    {
        using Database db = Shop();
        Assert.Equal(
            new object?[] { true, true, false },
            Column(db.Query("SELECT EXISTS (SELECT 1 FROM orders o WHERE o.person_id = p.id) AS has_orders FROM people p ORDER BY p.id")));
    }

    [Fact]
    public void Exists_InsideExists_CanReachTheOutermostRow()
    {
        using Database db = Shop();
        Assert.Equal(
            new object?[] { "Ann" },
            Column(db.Query("""
                SELECT name FROM people p
                WHERE EXISTS (
                    SELECT 1 FROM orders o
                    WHERE o.person_id = p.id AND EXISTS (SELECT 1 FROM orders big WHERE big.person_id = p.id AND big.total > 15))
                """)));
    }

    [Fact]
    public void Exists_OverAnAggregate_IsTrueEvenWhenTheCountIsZero()
    {
        using Database db = Shop();
        Assert.Equal(true, db.Scalar("SELECT EXISTS (SELECT COUNT(*) FROM orders WHERE total > 100)"));
    }

    [Fact]
    public void Exists_WithItsOwnLimit_KeepsIt()
    {
        using Database db = Shop();
        Assert.Equal(false, db.Scalar("SELECT EXISTS (SELECT 1 FROM orders LIMIT 0)"));
    }

    [Fact]
    public void Exists_InJoinCondition_SeesTheJoinedRows()
    {
        using Database db = Shop();
        Assert.Equal(
            new object?[] { 1, 2, 3 },
            Column(db.Query("""
                SELECT o.id FROM people p JOIN orders o ON o.person_id = p.id
                WHERE EXISTS (SELECT 1 FROM people q WHERE q.id = o.person_id AND q.deleted = FALSE) ORDER BY o.id
                """)));
    }

    [Fact]
    public void Delete_WhereExists_RemovesMatchingRows()
    {
        using Database db = Shop();
        db.Execute("DELETE FROM people WHERE NOT EXISTS (SELECT 1 FROM orders WHERE orders.person_id = people.id)");
        Assert.Equal(new object?[] { 1, 2 }, Column(db.Query("SELECT id FROM people ORDER BY id")));
    }

    [Fact]
    public void Update_WhereExists_ChangesMatchingRows()
    {
        using Database db = Shop();
        db.Execute("UPDATE people SET name = 'X' WHERE EXISTS (SELECT 1 FROM orders o WHERE o.person_id = people.id AND o.total > 15)");
        Assert.Equal(new object?[] { "X", "Bob", "Cy" }, Column(db.Query("SELECT name FROM people ORDER BY id")));
    }

    [Fact]
    public void Exists_OfAMissingTable_IsAnError() =>
        Assert.Throws<InvalidOperationException>(() =>
        {
            using Database db = Shop();
            db.Scalar("SELECT EXISTS (SELECT 1 FROM nowhere)");
        });

    [Fact]
    public void Exists_OfAMissingColumn_IsAnError() =>
        Assert.Throws<InvalidOperationException>(() =>
        {
            using Database db = Shop();
            db.Scalar("SELECT EXISTS (SELECT 1 FROM orders WHERE nope = 1)");
        });

    [Theory]
    [InlineData("SELECT EXISTS (1)")]
    [InlineData("SELECT EXISTS")]
    [InlineData("SELECT EXISTS (SELECT 1")]
    public void Exists_Malformed_IsAFormatError(string sql)
    {
        using Database db = Shop();
        Assert.Throws<FormatException>(() => db.Scalar(sql));
    }
}
