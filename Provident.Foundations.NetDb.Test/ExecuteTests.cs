using System.Data;

namespace Provident.Foundations.NetDb.Test;

/// <summary>
/// <see cref="Database.Execute"/> as a whole: all-or-nothing scripts, statement boundaries and error reports.
/// </summary>
public class ExecuteTests
{
    [Fact]
    public void FailingStatement_LeavesTheDatabaseUntouched()
    {
        using Database db = new Database();
        db.Execute("CREATE TABLE t (a INT)");
        DataTable before = db.Read(() => db.Table("t"));
        db.Write(() => db.Table("t").Rows.Add(1));

        var e = Assert.Throws<InvalidOperationException>(() => db.Execute("""
                                                                          CREATE TABLE u (a INT);
                                                                          ALTER TABLE t ADD b INT DEFAULT 2;
                                                                          DROP TABLE t;
                                                                          DROP TABLE nope;
                                                                          """));

        Assert.Equal("Line 4: Table 'nope' does not exist.", e.Message);
        Assert.Equal(["t"], db.TableNames);
        db.Read(() =>
        {
            Assert.Same(before, db.Table("t"));
            Assert.Single(before.Columns);
            Assert.Equal(1, before.Rows[0]["a"]);
        });
    }

    [Fact]
    public void Separators_AreOptional()
    {
        using Database db = new Database();
        db.Execute("""
                   CREATE TABLE a (x INT)
                   GO
                   CREATE TABLE b (x INT);;
                   CREATE TABLE c (x INT)
                   COMMENT ON TABLE c IS 'c'
                   COMMENT ON COLUMN audience_builder.c.x IS NULL;
                   """);

        Assert.Equal(3, db.Count);
    }

    [Fact]
    public void Comment_OnMissingColumn_Fails()
    {
        using Database db = new Database();
        db.Execute("CREATE TABLE t (a INT)");

        Assert.Contains("Column 'b' does not exist", Assert.Throws<InvalidOperationException>(() => db.Execute("COMMENT ON COLUMN t.b IS 'x'")).Message);
    }

    [Fact]
    public void UnsupportedOrStrayText_IsASyntaxError()
    {
        using Database db = new Database();
        Assert.Equal("Line 1: Unsupported statement starting with 'MERGE'.", Assert.Throws<FormatException>(() => db.Execute("MERGE INTO t")).Message);
        Assert.Equal("Line 2: Unsupported statement starting with 'a'.",
            Assert.Throws<FormatException>(() => db.Execute("CREATE TABLE t (x INT);\n a")).Message);
        Assert.Equal(0, db.Count);
    }
}
