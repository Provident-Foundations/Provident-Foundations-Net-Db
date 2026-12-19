using System.Data;

namespace Provident.Foundations.NetDb.Test;

/// <summary>
/// Primary, unique and foreign keys, added in CREATE TABLE or ALTER TABLE, and dropped.
/// </summary>
public class KeyTests
{
    /// <summary>
    /// Makes a database with parent p (id, primary key; code) holding (1, "one"), and child c (id, pid) holding (10, 1).
    /// </summary>
    /// <returns>
    /// The database.
    /// </returns>
    private static Database ParentAndChild()
    {
        Database db = new Database();
        db.Execute("""
                   CREATE TABLE p (id INT PRIMARY KEY, code STRING);
                   CREATE TABLE c (id INT, pid INT);
                   """);
        db.Write(() =>
        {
            db.Table("p").Rows.Add(1, "one");
            db.Table("c").Rows.Add(10, 1);
        });
        return db;
    }

    [Fact]
    public void ForeignKey_RefusesDeletingAReferencedParentRow()
    {
        using Database db = ParentAndChild();
        db.Execute("ALTER TABLE c ADD CONSTRAINT fk FOREIGN KEY (pid) REFERENCES p (id)");

        Assert.Equal(Rule.None, db.Read(() => ((ForeignKeyConstraint)db.Table("c").Constraints["fk"]!).DeleteRule));
        Assert.ThrowsAny<DataException>(() => db.Write(() => db.Table("p").Rows[0].Delete()));
        Assert.Equal(1, db.Read(() => db.Table("p").Rows.Count));
    }

    [Fact]
    public void ForeignKey_WithoutParentColumns_UsesThePrimaryKey()
    {
        using Database db = ParentAndChild();
        db.Execute("ALTER TABLE c ADD FOREIGN KEY (pid) REFERENCES p");

        Assert.Equal("id", db.Read(() => ((ForeignKeyConstraint)db.Table("c").Constraints["c_pid_fkey"]!).RelatedColumns.Single().ColumnName));
    }

    [Theory]
    [InlineData("ALTER TABLE c ADD FOREIGN KEY (pid) REFERENCES nope (id)", "Table 'nope' does not exist.")]
    [InlineData("ALTER TABLE c ADD FOREIGN KEY (pid) REFERENCES p (code)", "cannot reference 'code'")]
    [InlineData("ALTER TABLE p ADD x INT; ALTER TABLE c ADD FOREIGN KEY (pid) REFERENCES p (x)", "are not a primary key or unique key")]
    [InlineData("ALTER TABLE c ADD FOREIGN KEY (id, pid) REFERENCES p (id)", "has 2 columns but (id) has 1")]
    public void ForeignKey_BadDefinitions_Fail(string sql, string message)
    {
        using Database db = ParentAndChild();
        Assert.Contains(message, Assert.Throws<InvalidOperationException>(() => db.Execute(sql)).Message);
        db.Read(() => Assert.Empty(db.Table("c").Constraints));
    }

    [Fact]
    public void ForeignKey_OverOrphanRows_FailsAndChangesNothing()
    {
        using Database db = ParentAndChild();
        db.Write(() => db.Table("c").Rows.Add(11, 99));

        Assert.Throws<InvalidOperationException>(() => db.Execute("ALTER TABLE c ADD FOREIGN KEY (pid) REFERENCES p"));
        db.Read(() => Assert.Empty(db.Table("c").Constraints));
    }

    [Fact]
    public void PrimaryKey_Twice_Fails()
    {
        using Database db = ParentAndChild();
        Assert.Contains("already has primary key 'p_pkey'",
            Assert.Throws<InvalidOperationException>(() => db.Execute("ALTER TABLE p ADD PRIMARY KEY (code)")).Message);
    }

    [Fact]
    public void PrimaryKey_OverNullsOrDuplicates_FailsAndLeavesColumnsNullable()
    {
        using Database db = ParentAndChild();
        db.Write(() => db.Table("c").Rows.Add(10, DBNull.Value));

        Assert.Contains("holds nulls", Assert.Throws<InvalidOperationException>(() => db.Execute("ALTER TABLE c ADD PRIMARY KEY (pid)")).Message);
        Assert.Throws<InvalidOperationException>(() => db.Execute("ALTER TABLE c ADD PRIMARY KEY (id)"));
        db.Read(() =>
        {
            Assert.Empty(db.Table("c").PrimaryKey);
            Assert.True(db.Table("c").Columns["id"]!.AllowDBNull);
        });
    }

    [Fact]
    public void DropConstraint_RefusesAKeyThatAForeignKeyReferences()
    {
        using Database db = ParentAndChild();
        db.Execute("ALTER TABLE c ADD CONSTRAINT fk FOREIGN KEY (pid) REFERENCES p");

        Assert.Contains("referenced by foreign key 'fk'",
            Assert.Throws<InvalidOperationException>(() => db.Execute("ALTER TABLE p DROP CONSTRAINT p_pkey")).Message);

        db.Execute("ALTER TABLE c DROP CONSTRAINT fk; ALTER TABLE p DROP CONSTRAINT p_pkey");
        db.Read(() =>
        {
            Assert.Empty(db.Table("p").PrimaryKey);
            Assert.Empty(db.Table("c").Constraints);
        });
    }

    [Fact]
    public void Unique_OverDuplicates_Fails()
    {
        using Database db = ParentAndChild();
        db.Write(() => db.Table("p").Rows.Add(2, "one"));

        Assert.Throws<InvalidOperationException>(() => db.Execute("ALTER TABLE p ADD CONSTRAINT uq UNIQUE (code)"));
        db.Read(() => Assert.Null(db.Table("p").Constraints["uq"]));
    }
}
