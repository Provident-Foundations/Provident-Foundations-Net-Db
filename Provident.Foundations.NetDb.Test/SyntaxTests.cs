using System.Data;
using Provident.Foundations.NetDb.Syntax;
using Provident.Foundations.NetDb.Syntax.Actions;
using Provident.Foundations.NetDb.Syntax.Definitions;
using Provident.Foundations.NetDb.Syntax.Expressions;
using Provident.Foundations.NetDb.Syntax.Statements;

namespace Provident.Foundations.NetDb.Test;

/// <summary>
/// <see cref="ScriptParser.Parse"/>: the syntax trees it builds, apart from any database.
/// </summary>
public class SyntaxTests
{
    [Fact]
    public void Select_BecomesATreeOfWhatWasWritten()
    {
        var select = Assert.IsType<SelectStatement>(Assert.Single(ScriptParser.Parse(
            "SELECT DISTINCT a + 1 AS b, t.* FROM dbo.t x WHERE c IS NOT NULL AND d IN (1, @p) ORDER BY 2 DESC LIMIT 5")));

        Assert.True(select.Distinct);
        Assert.Equal(("t", "x"), (select.Table, select.Alias));
        Assert.Equal(new BinaryExpression(1, BinaryOperator.Add, new ColumnReference(1, null, "a"), new Literal(1, 1)), select.Items[0].Value);
        Assert.Equal("b", select.Items[0].Alias);
        Assert.True(Assert.IsType<ColumnReference>(select.Items[1].Value) is { IsStar: true, Qualifier: "t" });

        var where = Assert.IsType<BinaryExpression>(select.Where);
        Assert.Equal(BinaryOperator.And, where.Operator);
        Assert.Equal(new IsNullExpression(1, new ColumnReference(1, null, "c"), Negated: true), where.Left);
        var @in = Assert.IsType<InExpression>(where.Right);
        Assert.Equal(new Parameter(1, "@p"), @in.Items[1]);
        Assert.Equal(new OrderItem(new Literal(1, 2), Descending: true, NullsFirst: false), Assert.Single(select.OrderBy));
        Assert.Equal(new Literal(1, 5), select.Limit);
        Assert.False(select.IsGrouped);
    }

    [Fact]
    public void Aggregates_AreFoundAnywhereInTheTree()
    {
        SelectStatement select = (SelectStatement)ScriptParser.Parse("SELECT 1 + CASE WHEN SUM(a) > 0 THEN 1 END FROM t")[0];

        Assert.True(select.Items[0].Value.HasAggregate);
        Assert.True(select.IsGrouped);
    }

    [Fact]
    public void CreateTable_HoldsColumnsAndKeysInOrder()
    {
        CreateTableStatement create = (CreateTableStatement)ScriptParser.Parse("""
            CREATE TABLE IF NOT EXISTS t (
                id INT IDENTITY(10, 5) PRIMARY KEY,
                name VARCHAR(20) NOT NULL DEFAULT ('x'::text),
                parent INT CONSTRAINT fk REFERENCES t (id) ON DELETE CASCADE,
                UNIQUE (name)
            )
            """)[0];

        Assert.True(create.IfNotExists);
        Assert.Equal(["id", "name", "parent"], create.Columns.Select(c => c.Name));
        Assert.Equal(new ColumnDefinition(2, "id", new ColumnType(typeof(int), -1)) { Identity = true, AllowNull = false, Increment = (10, 5) },
            create.Columns[0]);
        Assert.Equal((20, false, "'x'"), (create.Columns[1].Type.MaxLength, create.Columns[1].AllowNull, create.Columns[1].Default));
        Assert.Equal([typeof(PrimaryKeyDefinition), typeof(ForeignKeyDefinition), typeof(UniqueKeyDefinition)], create.Keys.Select(k => k.GetType()));
        ForeignKeyDefinition fk = (ForeignKeyDefinition)create.Keys[1];
        Assert.Equal(("fk", "t", Rule.Cascade), (fk.Name, fk.Parent, fk.OnDelete));
    }

    [Fact]
    public void AlterTable_ReadsEachActionIntoItsOwnNode()
    {
        AlterTableStatement alter = (AlterTableStatement)ScriptParser.Parse(
            "ALTER TABLE t ADD a INT, b INT, ALTER COLUMN a SET NOT NULL, ALTER COLUMN b DROP DEFAULT, RENAME TO u")[0];

        Assert.Equal([typeof(AddColumnAction), typeof(AddColumnAction), typeof(SetNullabilityAction), typeof(SetDefaultAction), typeof(RenameTableAction)],
            alter.Actions.Select(a => a.GetType()));
        Assert.Equal(new SetNullabilityAction(1, "a", AllowNull: false), alter.Actions[2]);
        Assert.Equal(new SetDefaultAction(1, "b", "NULL"), alter.Actions[3]);
        Assert.Equal(new RenameTableAction(1, "u"), alter.Actions[4]);
    }

    [Fact]
    public void TruncateIsADelete_AndSetLeavesNoStatement()
    {
        List<SqlStatement> script = ScriptParser.Parse("SET NOCOUNT ON; TRUNCATE TABLE t; GO");

        Assert.Equal(new DeleteStatement(1, "t"), Assert.Single(script));
    }

    [Fact]
    public void Parsing_NeedsNoTables()
    {
        Assert.Single(ScriptParser.Parse("UPDATE missing SET nope = DEFAULT WHERE what = 1"));
    }

    [Fact]
    public void ASyntaxErrorAnywhere_StopsTheScriptBeforeItRuns()
    {
        using Database db = new Database();

        // The DROP would fail, but the whole script is parsed first, so the syntax error is what is reported.
        var e = Assert.Throws<FormatException>(() => db.Execute("DROP TABLE missing;\nSELECT 1 +"));

        Assert.Equal("Line 2: Expected a value but the statement ended.", e.Message);
    }
}
