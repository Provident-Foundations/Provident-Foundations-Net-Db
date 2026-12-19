namespace Provident.Foundations.NetDb.Test;

/// <summary>
/// Table and column descriptions: <c>COMMENT ON</c>, <see cref="IDatabaseSchema.GetDescription"/> and persistence.
/// </summary>
public sealed class DescriptionTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"fakedb-test-{Guid.NewGuid():N}.fakedb");

    /// <summary>
    /// Deletes the test's files.
    /// </summary>
    public void Dispose()
    {
        foreach (string file in new[] { _path, _path + ".log", _path + ".tmp", _path + ".bak" })
        {
            File.Delete(file);
        }
    }

    [Fact]
    public void CommentOn_SavesAndRemovesDescriptions()
    {
        using Database db = new Database();
        db.Execute("CREATE TABLE t (a INT, b INT)");

        db.Execute("COMMENT ON TABLE t IS 'It''s a table'; COMMENT ON COLUMN t.a IS 'First'");

        Assert.Equal("It's a table", db.GetDescription("t"));
        Assert.Equal("First", db.GetDescription("t", "A"));
        Assert.Null(db.GetDescription("t", "b"));

        db.Execute("COMMENT ON COLUMN t.a IS NULL");
        db.SetDescription("t", null, "");

        Assert.Null(db.GetDescription("t", "a"));
        Assert.Null(db.GetDescription("t"));
    }

    [Fact]
    public void Description_OfMissingColumn_Fails()
    {
        using Database db = new Database();
        db.Execute("CREATE TABLE t (a INT)");

        Assert.Throws<InvalidOperationException>(() => db.GetDescription("t", "b"));
        Assert.Throws<InvalidOperationException>(() => db.SetDescription("t", "b", "x"));
    }

    [Fact]
    public void RenamingAColumn_MovesItsDescription_AndDroppingRemovesIt()
    {
        using Database db = new Database();
        db.Execute("CREATE TABLE t (a INT, b INT); COMMENT ON COLUMN t.a IS 'A'; COMMENT ON COLUMN t.b IS 'B'");

        db.RenameColumn("t", "a", "z");
        db.DropColumn("t", "b");

        Assert.Equal("A", db.GetDescription("t", "z"));
        db.Execute("ALTER TABLE t ADD b INT");
        Assert.Null(db.GetDescription("t", "b"));
    }

    [Fact]
    public void FailedScript_UndoesDescriptions()
    {
        using Database db = new Database();
        db.Execute("CREATE TABLE t (a INT); COMMENT ON COLUMN t.a IS 'old'");

        Assert.Throws<InvalidOperationException>(() => db.Execute("COMMENT ON COLUMN t.a IS 'new'; DROP TABLE nope"));

        Assert.Equal("old", db.GetDescription("t", "a"));
    }

    [Fact]
    public void Descriptions_SurviveReopening_AndACrash()
    {
        Database db = new Database(_path) { CheckpointInterval = TimeSpan.Zero };
        db.Execute("CREATE TABLE t (a INT, b INT); COMMENT ON TABLE t IS 'Table'; COMMENT ON COLUMN t.a IS 'Column a'");
        db.Checkpoint();
        db.Execute("COMMENT ON COLUMN t.b IS 'Column b'");
        db.Abandon();

        using Database loaded = new Database(_path) { CheckpointInterval = TimeSpan.Zero };
        Assert.Equal("Table", loaded.GetDescription("t"));
        Assert.Equal("Column a", loaded.GetDescription("t", "a"));
        Assert.Equal("Column b", loaded.GetDescription("t", "b"));
    }

    [Fact]
    public void Descriptions_SurviveACleanClose()
    {
        using (Database db = new Database(_path) { CheckpointInterval = TimeSpan.Zero })
        {
            db.Execute("CREATE TABLE t (a INT); COMMENT ON TABLE t IS 'Table'; COMMENT ON COLUMN t.a IS 'Column a'");
        }

        using Database loaded = new Database(_path) { CheckpointInterval = TimeSpan.Zero };
        Assert.Equal("Table", loaded.GetDescription("t"));
        Assert.Equal("Column a", loaded.GetDescription("t", "a"));
    }
}
