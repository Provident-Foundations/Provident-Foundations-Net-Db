using System.Data;

namespace Provident.Foundations.NetDb.Test;

/// <summary>
/// ALTER TABLE: adding, dropping, changing and renaming columns, and renaming tables.
/// </summary>
public class AlterTableTests
{
    /// <summary>
    /// Makes a database with t (a INT, b STRING DEFAULT '7', c INT) holding (1, "10", 100) and (2, "20", 200).
    /// </summary>
    /// <returns>
    /// The database.
    /// </returns>
    private static Database TableWithRows()
    {
        Database db = new Database();
        db.Execute("CREATE TABLE t (a INT, b STRING DEFAULT '7', c INT)");
        db.Write(() =>
        {
            db.Table("t").Rows.Add(1, "10", 100);
            db.Table("t").Rows.Add(2, "20", 200);
        });
        return db;
    }

    /// <summary>
    /// Reads one column of every row of t.
    /// </summary>
    /// <param name="db">The database.</param>
    /// <param name="column">The column's name.</param>
    /// <returns>
    /// The values, in row order.
    /// </returns>
    private static List<object> Values(Database db, string column) =>
        db.Read(() => db.Table("t").Rows.Cast<DataRow>().Select(row => row[column]).ToList());

    [Fact]
    public void AddColumn_FillsExistingRowsWithTheDefault()
    {
        using Database db = TableWithRows();
        db.Execute("ALTER TABLE t ADD COLUMN d INT NOT NULL DEFAULT 5");

        Assert.Equal([5, 5], Values(db, "d"));
        db.Read(() => Assert.All(db.Table("t").Rows.Cast<DataRow>(), row => Assert.Equal(DataRowState.Unchanged, row.RowState)));
    }

    [Fact]
    public void AddColumn_NotNullWithoutDefault_FailsWhenThereAreRows()
    {
        using Database db = TableWithRows();
        Assert.Contains("NOT NULL with no default", Assert.Throws<InvalidOperationException>(() => db.Execute("ALTER TABLE t ADD d INT NOT NULL")).Message);
        Assert.Equal(3, db.Read(() => db.Table("t").Columns.Count));
    }

    [Fact]
    public void AddColumn_Identity_NumbersExistingRows()
    {
        using Database db = TableWithRows();
        db.Execute("ALTER TABLE t ADD n INT IDENTITY(1, 1)");

        Assert.Equal([1, 2], Values(db, "n"));
        Assert.Equal(3, db.Write(() => db.Table("t").Rows.Add(3, "30", 300)["n"]));
    }

    [Fact]
    public void Add_SqlServerList_AddsEachColumn()
    {
        using Database db = TableWithRows();
        db.Execute("ALTER TABLE t ADD d INT, e STRING, CONSTRAINT uq UNIQUE (a)");

        db.Read(() =>
        {
            Assert.Equal(5, db.Table("t").Columns.Count);
            Assert.NotNull(db.Table("t").Constraints["uq"]);
        });
    }

    [Fact]
    public void DropColumn_RefusesColumnsThatKeysOrIndexesUse()
    {
        using Database db = TableWithRows();
        db.Execute("ALTER TABLE t ADD PRIMARY KEY (a); CREATE INDEX ix ON t (c)");

        Assert.Contains("key 't_pkey' uses it", Assert.Throws<InvalidOperationException>(() => db.Execute("ALTER TABLE t DROP COLUMN a")).Message);
        Assert.Contains("index 'ix' uses it", Assert.Throws<InvalidOperationException>(() => db.Execute("ALTER TABLE t DROP COLUMN c")).Message);

        db.Execute("ALTER TABLE t DROP COLUMN b");
        Assert.Equal(["a", "c"], db.Read(() => db.Table("t").Columns.Cast<DataColumn>().Select(c => c.ColumnName).ToList()));
    }

    [Fact]
    public void BareDrop_DropsTheColumnOrElseTheConstraint()
    {
        using Database db = TableWithRows();
        db.Execute("ALTER TABLE t ADD CONSTRAINT uq UNIQUE (a)");
        db.Execute("ALTER TABLE t DROP uq, b");

        db.Read(() =>
        {
            Assert.Empty(db.Table("t").Constraints);
            Assert.Null(db.Table("t").Columns["b"]);
        });
    }

    [Fact]
    public void ChangeType_WithRows_ConvertsValuesAndKeepsPositionAndRowState()
    {
        using Database db = TableWithRows();
        db.Execute("ALTER TABLE t ALTER COLUMN b TYPE BIGINT");

        db.Read(() =>
        {
            DataColumn b = db.Table("t").Columns["b"]!;
            Assert.Equal(typeof(long), b.DataType);
            Assert.Equal(1, b.Ordinal);
            Assert.Equal(7L, b.DefaultValue);
            Assert.All(db.Table("t").Rows.Cast<DataRow>(), row => Assert.Equal(DataRowState.Unchanged, row.RowState));
        });
        Assert.Equal([10L, 20L], Values(db, "b"));
    }

    [Fact]
    public void ChangeType_ValueThatDoesNotConvert_FailsAndKeepsTheColumn()
    {
        using Database db = TableWithRows();
        db.Write(() => db.Table("t").Rows.Add(3, "abc", 300));

        Assert.Contains("'abc', cannot be converted to Int32",
            Assert.Throws<InvalidOperationException>(() => db.Execute("ALTER TABLE t ALTER COLUMN b TYPE INT")).Message);
        Assert.Equal(typeof(string), db.Read(() => db.Table("t").Columns["b"]!.DataType));
    }

    [Fact]
    public void ChangeType_InTheSameWriteAsRowChanges_ConvertsTheNewValues()
    {
        using Database db = TableWithRows();
        db.Write(() =>
        {
            db.Table("t").Rows[0]["b"] = "11";
            db.Table("t").Rows[1].Delete();
            db.Table("t").Rows.Add(3, "33", 300);
            db.ChangeColumnType("t", "b", typeof(int));
        });

        Assert.Equal([11, 33], Values(db, "b"));
    }

    [Fact]
    public void ChangeLength_TooShortForAValue_Fails()
    {
        using Database db = TableWithRows();
        Assert.Contains("longer than 1 characters",
            Assert.Throws<InvalidOperationException>(() => db.Execute("ALTER TABLE t ALTER COLUMN b TYPE VARCHAR(1)")).Message);

        db.Execute("ALTER TABLE t ALTER COLUMN b TYPE VARCHAR(2)");
        Assert.Equal(2, db.Read(() => db.Table("t").Columns["b"]!.MaxLength));
    }

    [Fact]
    public void SqlServerAlterColumn_IsNullableUnlessNotNullIsGiven()
    {
        using Database db = TableWithRows();
        db.Execute("ALTER TABLE t ALTER COLUMN a BIGINT NOT NULL");
        Assert.False(db.Read(() => db.Table("t").Columns["a"]!.AllowDBNull));

        db.Execute("ALTER TABLE t ALTER COLUMN a BIGINT");
        Assert.True(db.Read(() => db.Table("t").Columns["a"]!.AllowDBNull));
    }

    [Fact]
    public void SetAndDropNotNullAndDefault()
    {
        using Database db = TableWithRows();

        db.Execute("ALTER TABLE t ALTER COLUMN c SET NOT NULL, ALTER COLUMN c SET DEFAULT 3");
        db.Read(() =>
        {
            Assert.False(db.Table("t").Columns["c"]!.AllowDBNull);
            Assert.Equal(3, db.Table("t").Columns["c"]!.DefaultValue);
        });

        db.Execute("ALTER TABLE t ALTER c DROP NOT NULL, ALTER c DROP DEFAULT");
        db.Read(() =>
        {
            Assert.True(db.Table("t").Columns["c"]!.AllowDBNull);
            Assert.Equal(DBNull.Value, db.Table("t").Columns["c"]!.DefaultValue);
        });

        db.Write(() => db.Table("t").Rows.Add(3, "30", DBNull.Value));
        Assert.Contains("holds nulls", Assert.Throws<InvalidOperationException>(() => db.Execute("ALTER TABLE t ALTER COLUMN c SET NOT NULL")).Message);
    }

    [Fact]
    public void Modify_RestatesTheWholeColumn()
    {
        using Database db = TableWithRows();
        db.Execute("ALTER TABLE t MODIFY COLUMN b VARCHAR(5) NOT NULL DEFAULT 'q'");

        db.Read(() =>
        {
            DataColumn b = db.Table("t").Columns["b"]!;
            Assert.Equal(5, b.MaxLength);
            Assert.False(b.AllowDBNull);
            Assert.Equal("q", b.DefaultValue);
        });
    }

    [Fact]
    public void Rename_TableAndColumn_UpdatesIndexes()
    {
        using Database db = TableWithRows();
        db.Execute("CREATE INDEX ix ON t (a, c); ALTER TABLE t RENAME TO u, RENAME COLUMN a TO z");

        Assert.Equal(["u"], db.TableNames);
        Assert.Equal("z", db.Read(() => db.Table("u").Columns[0].ColumnName));
        Assert.Equal(["z", "c"], db.GetIndexes("u").Single().Columns);
    }
}
