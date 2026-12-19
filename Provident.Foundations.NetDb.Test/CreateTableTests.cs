using System.Data;

namespace Provident.Foundations.NetDb.Test;

/// <summary>
/// CREATE TABLE: column types, rules, keys, options and syntax errors.
/// </summary>
public class CreateTableTests
{
    [Fact]
    public void Columns_GetTypesNullRulesDefaultsAndIdentity()
    {
        using Database db = new Database();
        db.Execute("""
                   CREATE TABLE dbo.t (
                       id    INT IDENTITY(10, 5) PRIMARY KEY,
                       name  VARCHAR(20) NOT NULL DEFAULT 'x',
                       price DECIMAL(10, 2),
                       flag  BIT DEFAULT ((1)),
                       at    TIMESTAMP WITH TIME ZONE,
                       kind  CHARACTER VARYING DEFAULT 'days'::character varying,
                   );
                   """);

        db.Read(() =>
        {
            DataTable t = db.Table("t");
            DataColumn id = t.Columns["id"]!;
            Assert.Equal(typeof(int), id.DataType);
            Assert.True(id.AutoIncrement);
            Assert.Equal(10, id.AutoIncrementSeed);
            Assert.Equal(5, id.AutoIncrementStep);
            Assert.False(id.AllowDBNull);
            Assert.Equal("t_pkey", t.Constraints.Cast<Constraint>().Single().ConstraintName);
            Assert.Equal([id], t.PrimaryKey);

            DataColumn name = t.Columns["name"]!;
            Assert.Equal(20, name.MaxLength);
            Assert.Equal("x", name.DefaultValue);
            Assert.False(name.AllowDBNull);
            Assert.Equal(typeof(decimal), t.Columns["price"]!.DataType);
            Assert.Equal(true, t.Columns["flag"]!.DefaultValue);
            Assert.Equal(typeof(DateTime), t.Columns["at"]!.DataType);
            Assert.Equal("days", t.Columns["kind"]!.DefaultValue);
        });
    }

    [Fact]
    public void TableLevelKeys_AreNamedAndComposite()
    {
        using Database db = new Database();
        db.Execute("CREATE TABLE p (a INT, b INT, CONSTRAINT pk PRIMARY KEY CLUSTERED (a, b), UNIQUE (b))");

        db.Read(() =>
        {
            DataTable p = db.Table("p");
            UniqueConstraint pk = (UniqueConstraint)p.Constraints["pk"]!;
            Assert.True(pk.IsPrimaryKey);
            Assert.Equal(["a", "b"], pk.Columns.Select(c => c.ColumnName));
            Assert.False(((UniqueConstraint)p.Constraints["p_b_key"]!).IsPrimaryKey);
        });
    }

    [Fact]
    public void InlineReferences_MakeForeignKeysWithSqlDefaultRules()
    {
        using Database db = new Database();
        db.Execute("""
                   CREATE TABLE p (id INT PRIMARY KEY);
                   CREATE TABLE c (
                       pid INT REFERENCES p ON DELETE CASCADE,
                       qid INT CONSTRAINT fk_q REFERENCES p (id) ON UPDATE SET NULL
                   );
                   """);

        db.Read(() =>
        {
            DataTable c = db.Table("c");
            ForeignKeyConstraint pid = (ForeignKeyConstraint)c.Constraints["c_pid_fkey"]!;
            Assert.Equal(Rule.Cascade, pid.DeleteRule);
            Assert.Equal(Rule.None, pid.UpdateRule);
            ForeignKeyConstraint qid = (ForeignKeyConstraint)c.Constraints["fk_q"]!;
            Assert.Equal(Rule.None, qid.DeleteRule);
            Assert.Equal(Rule.SetNull, qid.UpdateRule);
        });
    }

    [Fact]
    public void CommaBeforeAConstraint_ContinuesThePreviousColumn()
    {
        using Database db = new Database();
        db.Execute("CREATE TABLE t (a SHORT, NOT NULL, b INT)");

        db.Read(() =>
        {
            DataTable t = db.Table("t");
            Assert.Equal(2, t.Columns.Count);
            Assert.False(t.Columns["a"]!.AllowDBNull);
        });
    }

    [Fact]
    public void StorageOptions_AreIgnored()
    {
        using Database db = new Database();
        db.Execute("""
                   CREATE TABLE a (x INT) TABLESPACE ts_data;
                   CREATE TABLE b (x INT) ON [PRIMARY] WITH (DATA_COMPRESSION = PAGE)
                   CREATE TABLE c (x INT)
                   """);

        Assert.Equal(["a", "b", "c"], db.TableNames);
    }

    [Fact]
    public void QuotedNamesAndComments_AreRead()
    {
        using Database db = new Database();
        db.Execute("""
                   CREATE TABLE [my schema].[my table] (
                       "select" INT, -- a reserved word, quoted
                       /* a block
                          comment */ [a]]b] INT
                   )
                   """);

        Assert.Equal(["select", "a]b"], db.Read(() => db.Table("my table").Columns.Cast<DataColumn>().Select(c => c.ColumnName).ToList()));
    }

    [Fact]
    public void MissingComma_NamesTheColumnAndLine()
    {
        using Database db = new Database();
        var e = Assert.Throws<FormatException>(() => db.Execute("""
                                                                CREATE TABLE t (
                                                                    a INT
                                                                    b INT
                                                                )
                                                                """));

        Assert.Equal("Line 3: Expected ',' or ')' after column 'a' but found 'b'.", e.Message);
        Assert.Equal(0, db.Count);
    }

    [Fact]
    public void ExistingTable_FailsIgnoringCase_UnlessIfNotExists()
    {
        using Database db = new Database();
        db.Execute("CREATE TABLE t (a INT)");

        var e = Assert.Throws<InvalidOperationException>(() => db.Execute("\nCREATE TABLE T (b INT)"));
        Assert.Equal("Line 2: Table 'T' already exists.", e.Message);

        db.Execute("CREATE TABLE IF NOT EXISTS T (b INT)");
        Assert.Equal("a", db.Read(() => db.Table("t").Columns[0].ColumnName));
    }

    [Fact]
    public void UnsupportedTypeAndFunctionDefault_AreSyntaxErrors()
    {
        using Database db = new Database();
        Assert.Contains("Unsupported column type 'GEOGRAPHY'", Assert.Throws<FormatException>(() => db.Execute("CREATE TABLE t (a GEOGRAPHY)")).Message);
        Assert.Contains("now() are not supported", Assert.Throws<FormatException>(() => db.Execute("CREATE TABLE t (a DATETIME DEFAULT now())")).Message);
        Assert.Contains("abc is not a valid Int32", Assert.Throws<FormatException>(() => db.Execute("CREATE TABLE t (a INT DEFAULT abc)")).Message);
    }

    [Fact]
    public void SignedNumbers_InDefaultsAndIdentities_StillParse()
    {
        using Database db = new Database();
        db.Execute("CREATE TABLE t (id INT IDENTITY(10, -1), a INT DEFAULT -1, b DECIMAL(5, 2) DEFAULT (-1.5), c FLOAT DEFAULT 1e-3, d INT DEFAULT +2)");
        db.Execute("INSERT INTO t DEFAULT VALUES; INSERT INTO t DEFAULT VALUES");
        Assert.Equal([10, -1, -1.5m, 0.001f, 2], db.Query("SELECT * FROM t ORDER BY id DESC").Rows[0].ItemArray);
        Assert.Equal(9, db.Scalar("SELECT MIN(id) FROM t"));
    }
}
