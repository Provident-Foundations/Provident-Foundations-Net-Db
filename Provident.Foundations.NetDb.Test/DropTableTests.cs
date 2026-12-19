namespace Provident.Foundations.NetDb.Test;

/// <summary>
/// DROP TABLE, alone and with foreign keys in play.
/// </summary>
public class DropTableTests
{
    /// <summary>
    /// Makes a database with parent p and child c, which references p through foreign key fk.
    /// </summary>
    /// <returns>
    /// The database.
    /// </returns>
    private static Database ParentAndChild()
    {
        Database db = new Database();
        db.Execute("""
                   CREATE TABLE p (id INT PRIMARY KEY);
                   CREATE TABLE c (pid INT CONSTRAINT fk REFERENCES p);
                   """);
        return db;
    }

    [Fact]
    public void Drop_RemovesTheTable()
    {
        using Database db = ParentAndChild();
        db.Execute("DROP TABLE c");

        Assert.Equal(["p"], db.TableNames);
    }

    [Fact]
    public void Drop_RefusesAReferencedTable_UnlessCascade()
    {
        using Database db = ParentAndChild();
        Assert.Contains("referenced by foreign key 'fk' on table 'c'",
            Assert.Throws<InvalidOperationException>(() => db.Execute("DROP TABLE p")).Message);

        db.Execute("DROP TABLE p CASCADE");
        Assert.Equal(["c"], db.TableNames);
        db.Read(() => Assert.Empty(db.Table("c").Constraints));
    }

    [Fact]
    public void Drop_TablesListedTogether_MayReferenceEachOther()
    {
        using Database db = ParentAndChild();
        db.Execute("DROP TABLE p, c");

        Assert.Equal(0, db.Count);
    }

    [Fact]
    public void Drop_IfExists_SkipsMissingTables()
    {
        using Database db = ParentAndChild();
        db.Execute("DROP TABLE IF EXISTS nope");
        Assert.Contains("Table 'nope' does not exist", Assert.Throws<InvalidOperationException>(() => db.Execute("DROP TABLE nope")).Message);
        Assert.Equal(2, db.Count);
    }

    [Fact]
    public void DropTable_InCode_RemovesTheChildsOwnForeignKeys()
    {
        using Database db = ParentAndChild();
        db.DropTable("C");
        db.DropTable("p");

        Assert.Equal(0, db.Count);
    }
}
