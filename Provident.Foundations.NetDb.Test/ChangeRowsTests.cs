using System.Data;

namespace Provident.Foundations.NetDb.Test;

/// <summary>
/// INSERT, UPDATE, DELETE and TRUNCATE through <see cref="Database.Execute"/> and <see cref="Database.Query"/>.
/// </summary>
public class ChangeRowsTests
{
    /// <summary>
    /// Makes a database with t (id INT IDENTITY PRIMARY KEY, name VARCHAR(5) NOT NULL UNIQUE, qty INT DEFAULT 5), empty.
    /// </summary>
    /// <returns>
    /// The database.
    /// </returns>
    private static Database Empty()
    {
        Database db = new Database();
        db.Execute("CREATE TABLE t (id INT IDENTITY(1, 1) PRIMARY KEY, name VARCHAR(5) NOT NULL UNIQUE, qty INT DEFAULT 5)");
        return db;
    }

    /// <summary>
    /// Lists t's rows as text, in id order.
    /// </summary>
    /// <param name="db">The database.</param>
    /// <returns>
    /// One "id name qty" line per row.
    /// </returns>
    private static List<string> Rows(Database db) =>
        db.Query("SELECT id, name, qty FROM t ORDER BY id").Rows.Cast<DataRow>().Select(r => string.Join(" ", r.ItemArray)).ToList();

    [Fact]
    public void Insert_FillsDefaultsAndIdentity()
    {
        using Database db = Empty();
        Assert.Equal(2, db.Execute("INSERT INTO t (name) VALUES ('a'), ('b')"));
        Assert.Equal(1, db.Execute("INSERT INTO t VALUES ('c', 7)"));
        Assert.Equal(1, db.Execute("INSERT INTO t (name, qty) VALUES ('d', DEFAULT)"));
        Assert.Equal(["1 a 5", "2 b 5", "3 c 7", "4 d 5"], Rows(db));
    }

    [Fact]
    public void Insert_ConvertsValuesToTheColumnTypes()
    {
        using Database db = Empty();
        db.Execute("INSERT INTO t (name, qty) VALUES (@name, @qty), (42, '12'), ('x', NULL)", new
        {
            name = 'c',
            qty = 3L
        });
        Assert.Equal(["1 c 3", "2 42 12", "3 x "], Rows(db));
    }

    [Fact]
    public void Insert_ReturnsGeneratedValues()
    {
        using Database db = Empty();
        Assert.Equal(1, db.Scalar("INSERT INTO t (name) OUTPUT INSERTED.id VALUES ('a')"));
        DataTable returned = db.Query("INSERT INTO t (name) VALUES ('b'), ('c') RETURNING id, qty * 2 AS twice");
        Assert.Equal(["2 10", "3 10"], returned.Rows.Cast<DataRow>().Select(r => string.Join(" ", r.ItemArray)));
        Assert.Equal(4, db.Scalar("INSERT INTO t (name) VALUES ('d'); SELECT SCOPE_IDENTITY()"));
        Assert.Null(db.Scalar("SELECT SCOPE_IDENTITY()"));
    }

    [Fact]
    public void Insert_AcceptsAnIdentityValue()
    {
        using Database db = Empty();
        db.Execute("SET IDENTITY_INSERT t ON; INSERT INTO t (id, name) VALUES (10, 'a'); SET IDENTITY_INSERT t OFF");
        db.Execute("INSERT INTO t (name) VALUES ('b')");
        Assert.Equal(["10 a 5", "11 b 5"], Rows(db));
    }

    [Fact]
    public void Insert_FromSelect_CopiesRows()
    {
        using Database db = Empty();
        db.Execute("INSERT INTO t (name, qty) VALUES ('a', 1), ('b', 2)");
        Assert.Equal(2, db.Execute("INSERT INTO t (name, qty) SELECT UPPER(name) || '2', qty + 10 FROM t"));
        Assert.Equal(["1 a 1", "2 b 2", "3 A2 11", "4 B2 12"], Rows(db));
    }

    [Fact]
    public void Insert_ThatBreaksARule_FailsTheWholeScript()
    {
        using Database db = Empty();
        db.Execute("INSERT INTO t (name) VALUES ('a')");

        Assert.Contains("Line 2", Assert.Throws<InvalidOperationException>(() => db.Execute("INSERT INTO t (name) VALUES ('b');\nINSERT INTO t (name) VALUES ('A')")).Message);
        Assert.Contains("does not allow nulls", Assert.Throws<InvalidOperationException>(() => db.Execute("INSERT INTO t (name) VALUES (NULL)")).Message);
        Assert.Contains("longer than 5", Assert.Throws<InvalidOperationException>(() => db.Execute("INSERT INTO t (name) VALUES ('toolong')")).Message);
        Assert.Contains("cannot be converted", Assert.Throws<InvalidOperationException>(() => db.Execute("INSERT INTO t (name, qty) VALUES ('q', 'abc')")).Message);
        Assert.Contains("has 3 columns but the INSERT gives 1", Assert.Throws<InvalidOperationException>(() => db.Execute("INSERT INTO t VALUES (1)")).Message);
        Assert.Contains("names 2 columns but gives 1", Assert.Throws<InvalidOperationException>(() => db.Execute("INSERT INTO t (name, qty) VALUES ('q', 1), ('r')")).Message);
        Assert.Equal(["1 a 5"], Rows(db));
    }

    [Fact]
    public void Update_ComputesEverySetFromTheOldRow()
    {
        using Database db = Empty();
        db.Execute("INSERT INTO t (name, qty) VALUES ('a', 1), ('b', 2), ('c', 3)");
        Assert.Equal(2, db.Execute("UPDATE t SET qty = qty * 10, name = name || qty WHERE qty < 3"));
        Assert.Equal(["1 a1 10", "2 b2 20", "3 c 3"], Rows(db));
        Assert.Equal(1, db.Execute("UPDATE t AS x SET x.qty = DEFAULT WHERE x.name = @n", new
        {
            n = "C"
        }));
        Assert.Equal(["1 a1 10", "2 b2 20", "3 c 5"], Rows(db));
    }

    [Fact]
    public void Update_ReturnsOldAndNewValues()
    {
        using Database db = Empty();
        db.Execute("INSERT INTO t (name, qty) VALUES ('a', 1), ('b', 2)");
        DataTable output = db.Query("UPDATE t SET qty = qty + 1 OUTPUT DELETED.qty AS old, INSERTED.qty AS new WHERE name = 'b'");
        Assert.Equal([2, 3], output.Rows[0].ItemArray);
        Assert.Equal([1, 4], db.Query("UPDATE t SET qty = 4 WHERE name = 'a' RETURNING id, qty").Rows[0].ItemArray);
    }

    [Fact]
    public void Update_ThatBreaksAKey_ChangesNothing()
    {
        using Database db = Empty();
        db.Execute("INSERT INTO t (name) VALUES ('a'), ('b')");
        Assert.Throws<InvalidOperationException>(() => db.Execute("UPDATE t SET qty = 9; UPDATE t SET name = 'a' WHERE name = 'b'"));
        Assert.Contains("set twice", Assert.Throws<InvalidOperationException>(() => db.Execute("UPDATE t SET qty = 1, qty = 2")).Message);
        Assert.Equal(["1 a 5", "2 b 5"], Rows(db));
        db.Read(() => Assert.All(db.Table("t").Rows.Cast<DataRow>(), r => Assert.Equal(DataRowState.Unchanged, r.RowState)));
    }

    [Fact]
    public void Delete_RemovesMatchingRows()
    {
        using Database db = Empty();
        db.Execute("INSERT INTO t (name, qty) VALUES ('a', 1), ('b', 2), ('c', 3)");
        Assert.Equal(["b"], db.Query("DELETE FROM t WHERE qty = 2 RETURNING name").Rows.Cast<DataRow>().Select(r => r[0]));
        Assert.Equal(3, db.Scalar("DELETE t OUTPUT DELETED.id WHERE name = 'c'"));
        Assert.Equal(["1 a 1"], Rows(db));
        Assert.Equal(1, db.Execute("DELETE FROM t"));
        Assert.Empty(Rows(db));
    }

    [Fact]
    public void Delete_OfAReferencedRow_Fails()
    {
        using Database db = Empty();
        db.Execute("CREATE TABLE c (tid INT REFERENCES t (id)); INSERT INTO t (name) VALUES ('a'); INSERT INTO c VALUES (1)");
        Assert.Throws<InvalidOperationException>(() => db.Execute("DELETE FROM t"));
        Assert.Equal(1, db.Scalar("SELECT COUNT(*) FROM t"));
        Assert.Throws<InvalidOperationException>(() => db.Execute("INSERT INTO c VALUES (2)"));
    }

    [Fact]
    public void FailedScript_UndoesInsertsUpdatesAndDeletesAlike()
    {
        using Database db = Empty();
        db.Execute("INSERT INTO t (name, qty) VALUES ('a', 1), ('b', 2)");
        Assert.Contains("divide by zero", Assert.Throws<InvalidOperationException>(() => db.Write(() =>
        {
            db.Execute("INSERT INTO t (name) VALUES ('c'), ('d'); DELETE FROM t WHERE name IN ('a', 'd'); UPDATE t SET qty = 0");
            db.Execute("ALTER TABLE t ADD z INT; UPDATE t SET z = 1 / qty");
        })).Message);
        Assert.Throws<InvalidOperationException>(() => db.Execute("TRUNCATE TABLE t; INSERT INTO t (name) VALUES ('a'), ('a')"));
        Assert.Equal(["1 a 1", "2 b 2"], Rows(db));
        Assert.Equal(3, db.Read(() => db.Table("t").Columns.Count));
    }

    [Fact]
    public void Truncate_EmptiesTheTable()
    {
        using Database db = Empty();
        db.Execute("INSERT INTO t (name) VALUES ('a'), ('b')");
        Assert.Equal(2, db.Execute("TRUNCATE TABLE t"));
        Assert.Equal(0, db.Scalar("SELECT COUNT(*) FROM t"));
    }
}
