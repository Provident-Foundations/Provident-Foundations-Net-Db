using System.Data;

namespace Provident.Foundations.NetDb.Test;

/// <summary>
/// <see cref="Database.Write(Action)"/> and <see cref="Database.Read(Action)"/>: all-or-nothing writes
/// over rows and schema together, and the guards that keep changes inside writes.
/// </summary>
public class WriteTests
{
    /// <summary>
    /// Makes a database with t (a INT primary key, b STRING) holding (1, "one") and (2, "two").
    /// </summary>
    /// <returns>
    /// The database.
    /// </returns>
    private static Database Table()
    {
        Database db = new Database();
        db.Execute("CREATE TABLE t (a INT PRIMARY KEY, b STRING)");
        db.Write(() =>
        {
            db.Table("t").Rows.Add(1, "one");
            db.Table("t").Rows.Add(2, "two");
        });
        return db;
    }

    /// <summary>
    /// Describes t's columns, keys and rows, to compare before and after.
    /// </summary>
    /// <param name="db">The database.</param>
    /// <returns>
    /// One line per column, key and row.
    /// </returns>
    private static List<string> Snapshot(Database db) => db.Read(() =>
    {
        DataTable t = db.Table("t");
        return t.Columns.Cast<DataColumn>().Select(c => $"{c.ColumnName} {c.DataType.Name} {c.AllowDBNull} {c.DefaultValue}")
            .Concat(t.Constraints.Cast<Constraint>().Select(k => k.ConstraintName))
            .Concat(t.Rows.Cast<DataRow>().Select(r => $"{r.RowState} {string.Join(",", r.ItemArray)}"))
            .ToList();
    });

    [Fact]
    public void Success_AcceptsTheRows()
    {
        using Database db = Table();
        db.Read(() => Assert.All(db.Table("t").Rows.Cast<DataRow>(), r => Assert.Equal(DataRowState.Unchanged, r.RowState)));
    }

    [Fact]
    public void Failure_UndoesRowAndSchemaChangesTogether()
    {
        using Database db = Table();
        List<string> before = Snapshot(db);

        Assert.Throws<TimeoutException>(() => db.Write(() =>
        {
            DataTable t = db.Table("t");
            t.Rows.Add(3, "three");
            t.Rows[0]["b"] = "uno";
            t.Rows[1].Delete();
            db.Execute("ALTER TABLE t ADD c INT DEFAULT 5; ALTER TABLE t DROP COLUMN b; CREATE INDEX ix ON t (a)");
            t.Rows[0]["c"] = 6;
            db.ChangeColumnType("t", "c", typeof(long));
            db.SetColumnDefault("t", "c", 9L);
            throw new TimeoutException();
        }));

        Assert.Equal(before, Snapshot(db));
        Assert.Empty(db.GetIndexes("t"));
    }

    [Fact]
    public void Failure_RestoresADroppedColumnsValuesAndPosition()
    {
        using Database db = Table();
        db.Execute("ALTER TABLE t ADD c INT DEFAULT 7");
        List<string> before = Snapshot(db);

        Assert.Throws<TimeoutException>(() => db.Write(() =>
        {
            db.Table("t").Rows[0]["b"] = "changed first";
            db.DropColumn("t", "b");
            throw new TimeoutException();
        }));

        Assert.Equal(before, Snapshot(db));
    }

    [Fact]
    public void Failure_RestoresTheOriginalRetypedColumnObject()
    {
        using Database db = Table();
        DataColumn b = db.Read(() => db.Table("t").Columns["b"]!);
        db.Write(() => db.Table("t").Rows.Add(3, "3"));

        Assert.Throws<TimeoutException>(() => db.Write(() =>
        {
            db.Table("t").Rows.Cast<DataRow>().Where(r => (int)r["a"] < 3).ToList().ForEach(r => r["b"] = ((int)r["a"]).ToString());
            db.ChangeColumnType("t", "b", typeof(int));
            throw new TimeoutException();
        }));

        db.Read(() =>
        {
            Assert.Same(b, db.Table("t").Columns["b"]);
            Assert.Equal(["one", "two", "3"], db.Table("t").Rows.Cast<DataRow>().Select(r => (string)r["b"]));
        });
    }

    [Fact]
    public void Failure_RestoresADroppedTableWithItsRowsAndKeys()
    {
        using Database db = Table();
        db.Execute("CREATE TABLE c (a INT CONSTRAINT fk REFERENCES t)");
        db.Write(() => db.Table("c").Rows.Add(1));

        Assert.Throws<TimeoutException>(() => db.Write(() =>
        {
            db.Table("c").Rows.Add(2);
            db.DropTable("t", cascade: true);
            throw new TimeoutException();
        }));

        db.Read(() =>
        {
            Assert.Equal(2, db.Table("t").Rows.Count);
            Assert.Single(db.Table("t").PrimaryKey);
            Assert.NotNull(db.Table("c").Constraints["fk"]);
            Assert.Equal(1, db.Table("c").Rows.Count);
        });
        Assert.ThrowsAny<DataException>(() => db.Write(() => db.Table("t").Rows[0].Delete()));
    }

    [Fact]
    public void Failure_RejectsRowsThatBreakAKeyTheWriteAdded()
    {
        using Database db = new Database();
        db.Execute("CREATE TABLE t (a INT)");
        db.Write(() =>
        {
            db.Table("t").Rows.Add(1);
            db.Table("t").Rows.Add(1);
        });

        // Undoing the row change brings back a duplicate while the new key still exists.
        Assert.Throws<TimeoutException>(() => db.Write(() =>
        {
            db.Table("t").Rows[1]["a"] = 2;
            db.AddUnique("t", "uq", "a");
            throw new TimeoutException();
        }));

        db.Read(() =>
        {
            Assert.Empty(db.Table("t").Constraints);
            Assert.Equal([1, 1], db.Table("t").Rows.Cast<DataRow>().Select(r => (int)r["a"]));
        });
    }

    [Fact]
    public void NestedWrite_JoinsTheOuterOne()
    {
        using Database db = Table();
        Assert.Throws<TimeoutException>(() => db.Write(() =>
        {
            db.Write(() => db.Table("t").Rows.Add(3, "three"));
            db.Execute("CREATE TABLE u (a INT)");
            throw new TimeoutException();
        }));

        Assert.Equal(["t"], db.TableNames);
        Assert.Equal(2, db.Read(() => db.Table("t").Rows.Count));
    }

    [Fact]
    public void RowChanges_OutsideAWrite_Throw()
    {
        using Database db = Table();
        DataTable t = db.Read(() => db.Table("t"));

        Assert.Throws<InvalidOperationException>(() => t.Rows.Add(3, "three"));
        Assert.Throws<InvalidOperationException>(() => t.Rows[0]["b"] = "x");
        Assert.Throws<InvalidOperationException>(() => t.Rows[0].Delete());
        Assert.Throws<InvalidOperationException>(() => db.Read(() => db.Table("t").Rows.Add(3, "three")));
        Assert.Throws<InvalidOperationException>(() => t.Clear());
        Assert.Equal(2, db.Read(() => t.Rows.Count));
        Assert.Equal("one", db.Read(() => t.Rows[0]["b"]));
    }

    [Fact]
    public void ChangesAWriteCouldNotUndo_ThrowAndUndoTheWrite()
    {
        using Database db = Table();
        List<string> before = Snapshot(db);

        Assert.Throws<InvalidOperationException>(() => db.Write(() => db.Table("t").Rows.RemoveAt(0)));
        Assert.Throws<InvalidOperationException>(() => db.Write(() => db.Table("t").Clear()));
        Assert.Throws<InvalidOperationException>(() => db.Write(() =>
        {
            db.Table("t").Rows[0]["b"] = "x";
            db.Table("t").AcceptChanges();
        }));
        Assert.Equal(before, Snapshot(db));
    }

    [Fact]
    public void Locks_AreRequiredAndCannotBeRaised()
    {
        using Database db = Table();
        Assert.Contains("only inside Database.Read or Database.Write", Assert.Throws<InvalidOperationException>(() => db.Table("t")).Message);
        Assert.Contains("Cannot write inside Database.Read", Assert.Throws<InvalidOperationException>(() => db.Read(() => db.Execute("DROP TABLE t"))).Message);
        Assert.Equal(["t"], db.TableNames);
    }

    [Fact]
    public void NegativeCheckpointThreshold_DoesNotCheckpointAnInMemoryDatabase()
    {
        using Database db = Table();
        db.CheckpointLogSize = -1;

        db.Execute("INSERT INTO t VALUES (3, 'three')");

        Assert.Equal(3, db.Scalar("SELECT COUNT(*) FROM t"));
    }

    [Fact]
    public void TableSnapshot_IsDetachedFromDatabase()
    {
        using Database db = Table();
        DataTable snapshot = db.GetTableSnapshot("T");

        snapshot.Rows[0]["b"] = "changed";
        snapshot.Rows.Add(3, "three");
        snapshot.Columns.Add("extra", typeof(int));

        Assert.Equal("one", db.Scalar("SELECT b FROM t WHERE a = 1"));
        Assert.Equal(2, db.Scalar("SELECT COUNT(*) FROM t"));
        db.Read(() => Assert.False(db.Table("t").Columns.Contains("extra")));
        Assert.Throws<InvalidOperationException>(() => db.GetTableSnapshot("missing"));
    }

    [Fact]
    public void Table_ResolvesNamesIgnoringCase_AndThrowsForMissingTables()
    {
        using Database db = Table();

        db.Read(() =>
        {
            Assert.Same(db.Table("t"), db.Table("T"));
            InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => db.Table("missing"));
            Assert.Contains("missing", error.Message);
        });
    }
}
