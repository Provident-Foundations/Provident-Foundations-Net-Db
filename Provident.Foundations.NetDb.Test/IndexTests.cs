using System.Data;
using Provident.Foundations.NetDb.Execution;

namespace Provident.Foundations.NetDb.Test;

/// <summary>
/// CREATE INDEX and DROP INDEX.
/// </summary>
public class IndexTests
{
    /// <summary>
    /// Makes a database with t (a INT, b STRING) holding rows (1, "x") and (2, "x").
    /// </summary>
    /// <returns>
    /// The database.
    /// </returns>
    private static Database Table()
    {
        Database db = new Database();
        db.Execute("CREATE TABLE t (a INT, b STRING)");
        db.Write(() =>
        {
            db.Table("t").Rows.Add(1, "x");
            db.Table("t").Rows.Add(2, "x");
        });
        return db;
    }

    [Fact]
    public void PlainIndex_IsRecorded_AndNamedWhenUnnamed()
    {
        using Database db = Table();
        db.Execute("""
                   CREATE INDEX ix_b ON dbo.t USING btree (b DESC) INCLUDE (a) TABLESPACE ts_idx;
                   CREATE INDEX ON t (a, b)
                   """);

        Assert.Equal([("ix_b", ["b"]), ("t_a_b_idx", ["a", "b"])],
            db.GetIndexes("t").OrderBy(i => i.Name).Select(i => (i.Name, i.Columns)));
        db.Read(() => Assert.Empty(db.Table("t").Constraints));
    }

    [Fact]
    public void UniqueIndex_IsAUniqueConstraint()
    {
        using Database db = Table();
        db.Execute("CREATE UNIQUE NONCLUSTERED INDEX ux_a ON t (a)");

        db.Read(() => Assert.IsType<UniqueConstraint>(db.Table("t").Constraints["ux_a"]));
        Assert.Empty(db.GetIndexes("t"));
        Assert.Throws<InvalidOperationException>(() => db.Execute("CREATE UNIQUE INDEX ux_b ON t (b)"));
    }

    [Fact]
    public void BadIndexes_Fail()
    {
        using Database db = Table();
        Assert.Contains("Column 'nope' does not exist", Assert.Throws<InvalidOperationException>(() => db.Execute("CREATE INDEX ix ON t (nope)")).Message);
        Assert.Contains("Partial indexes", Assert.Throws<FormatException>(() => db.Execute("CREATE INDEX ix ON t (a) WHERE a > 0")).Message);

        db.Execute("CREATE INDEX ix ON t (a)");
        Assert.Contains("already has a key or index named 'IX'", Assert.Throws<InvalidOperationException>(() => db.Execute("CREATE INDEX IX ON t (b)")).Message);
        db.Execute("CREATE INDEX IF NOT EXISTS IX ON t (b)");
        Assert.Equal(["a"], db.GetIndexes("t").Single().Columns);
    }

    [Fact]
    public void DropIndex_PlainAndUnique()
    {
        using Database db = Table();
        db.Execute("CREATE INDEX ix ON t (b); CREATE UNIQUE INDEX ux ON t (a)");
        db.Execute("DROP INDEX ix; DROP INDEX ux ON t");

        Assert.Empty(db.GetIndexes("t"));
        db.Read(() => Assert.Empty(db.Table("t").Constraints));
        db.Execute("DROP INDEX IF EXISTS ix");
        Assert.Contains("Index 'ix' does not exist", Assert.Throws<InvalidOperationException>(() => db.Execute("DROP INDEX ix")).Message);
    }

    [Fact]
    public void DropIndex_NameInTwoTables_NeedsTheTable()
    {
        using Database db = Table();
        db.Execute("CREATE TABLE u (a INT); CREATE INDEX ix ON t (a); CREATE INDEX ix ON u (a)");

        Assert.Contains("name the table", Assert.Throws<InvalidOperationException>(() => db.Execute("DROP INDEX ix")).Message);
        db.Execute("DROP INDEX ix ON u");
        Assert.Empty(db.GetIndexes("u"));
        Assert.Single(db.GetIndexes("t"));
    }

    [Fact]
    public void DropIndex_RefusesThePrimaryKey()
    {
        using Database db = Table();
        db.Execute("ALTER TABLE t ADD CONSTRAINT pk PRIMARY KEY (a)");

        Assert.Throws<InvalidOperationException>(() => db.Execute("DROP INDEX pk"));
        db.Read(() => Assert.Single(db.Table("t").PrimaryKey));
    }

    [Fact]
    public void DropIndex_UsesCaseInsensitiveTableNames_AndReportsMissingTables()
    {
        using Database db = Table();
        db.Execute("CREATE INDEX ix ON t (a)");

        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => db.DropIndex("ix", "missing"));
        Assert.Contains("missing", error.Message);
        db.DropIndex("ix", "T");
        Assert.Empty(db.GetIndexes("t"));
    }

    [Fact]
    public void IndexedEqualityUsesCachedCandidates_AndRowWritesInvalidateThem()
    {
        using Database db = Table();
        db.Execute("CREATE INDEX ix_b ON t (b)");

        db.Read(() =>
        {
            DataTable table = db.Table("t");
            Assert.True(SqlIndexCatalog.TryGetEqualityRows(table, table.Columns["b"]!, "x", out IReadOnlyList<DataRow> candidates));
            Assert.Equal(2, candidates.Count);
        });

        Assert.Equal(2, db.Query("SELECT a FROM t WHERE b = 'x'").Rows.Count);
        db.Execute("INSERT INTO t VALUES (3, 'x')");

        db.Read(() =>
        {
            DataTable table = db.Table("t");
            Assert.True(SqlIndexCatalog.TryGetEqualityRows(table, table.Columns["b"]!, "x", out IReadOnlyList<DataRow> candidates));
            Assert.Equal(3, candidates.Count);
        });
        Assert.Equal(3, db.Query("SELECT a FROM t WHERE b = 'x'").Rows.Count);
    }

    [Fact]
    public void IndexedJoinReturnsTheSameMatchesAsTheJoinCondition()
    {
        using Database db = Table();
        db.Execute("CREATE TABLE u (id INT PRIMARY KEY, a INT); INSERT INTO u VALUES (1, 2), (2, 1); CREATE INDEX ix_u_a ON u (a)");

        Assert.Equal(["1", "2"], db.Query("SELECT t.a FROM t INNER JOIN u ON t.a = u.a ORDER BY t.a")
            .Rows.Cast<DataRow>().Select(row => Convert.ToString(row[0])).ToArray());
    }
}
