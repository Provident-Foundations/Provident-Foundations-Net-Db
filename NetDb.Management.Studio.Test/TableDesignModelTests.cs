using NetDb.Management.Studio.TableDesigner;
using Provident.Foundations.NetDb;

namespace NetDb.Management.Studio.Test;

public sealed class TableDesignModelTests
{
    private static SqlTypeInfo Type(string name) => TypeCatalog.Find(name)!;

    private static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> NoTables = new Dictionary<string, IReadOnlyList<string>>();

    private static List<DesignIssue> Errors(TableDesign design, IReadOnlyDictionary<string, IReadOnlyList<string>>? others = null) =>
        TableDesignValidator.Validate(design, others ?? NoTables).Where(i => i.Severity == IssueSeverity.Error).ToList();

    [Theory]
    [InlineData("VARCHAR", "hello", "'hello'")]
    [InlineData("VARCHAR", "it's", "'it''s'")]
    [InlineData("INT", " 42 ", "42")]
    [InlineData("BIT", "true", "1")]
    [InlineData("BIT", "No", "0")]
    [InlineData("DECIMAL", "1.50", "1.50")]
    [InlineData("DATE", "2026-01-31", "'2026-01-31'")]
    [InlineData("UNIQUEIDENTIFIER", "6F9619FF-8B86-D011-B42D-00C04FC964FF", "'6f9619ff-8b86-d011-b42d-00c04fc964ff'")]
    public void DefaultValue_FormatsLiterals(string type, string text, string expected)
    {
        Assert.True(DefaultValueText.TryFormat(Type(type), text, out string? literal, out string? error), error);
        Assert.Equal(expected, literal);
    }

    [Theory]
    [InlineData("INT", "abc")]
    [InlineData("INT", "1.5")]
    [InlineData("BIT", "maybe")]
    [InlineData("DATE", "tomorrow")]
    [InlineData("TINYINT", "300")]
    public void DefaultValue_RejectsBadText(string type, string text)
    {
        Assert.False(DefaultValueText.TryFormat(Type(type), text, out _, out string? error));
        Assert.False(string.IsNullOrEmpty(error));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("null")]
    public void DefaultValue_EmptyMeansNone(string? text)
    {
        Assert.True(DefaultValueText.TryFormat(Type("INT"), text, out string? literal, out _));
        Assert.Null(literal);
    }

    [Fact]
    public void TypeCatalog_MapsClrTypes()
    {
        foreach (SqlTypeInfo type in TypeCatalog.All)
        {
            Assert.Same(type, TypeCatalog.Find(type.SqlName));
        }

        Assert.Equal("INT", TypeCatalog.For(typeof(int)).SqlName);
        Assert.Equal("VARCHAR", TypeCatalog.For(typeof(string)).SqlName);
    }

    [Fact]
    public void Validator_AcceptsNewDefaultTable()
    {
        Assert.Empty(Errors(TableDesignLoader.CreateNew("Things")));
    }

    [Fact]
    public void Validator_FindsTableAndColumnProblems()
    {
        TableDesign design = TableDesignLoader.CreateNew(" ");
        design.AddColumn("id");
        design.AddColumn("");
        design.AddColumn("Bad").Length = 0;
        ColumnDesign age = design.AddColumn("Age");
        age.Type = Type("INT");
        age.Default = "x";

        List<DesignIssue> errors = Errors(design);

        Assert.Contains(errors, e => e.Property == nameof(TableDesign.Name));
        Assert.Contains(errors, e => e.Message.Contains("more than one column"));
        Assert.Contains(errors, e => e.Message.Contains("needs a name"));
        Assert.Contains(errors, e => e.Property == nameof(ColumnDesign.Length));
        Assert.Contains(errors, e => e.Property == nameof(ColumnDesign.Default));
    }

    [Fact]
    public void Validator_RejectsDuplicateTableAndEmptyTable()
    {
        Dictionary<string, IReadOnlyList<string>> others = new Dictionary<string, IReadOnlyList<string>> { ["People"] = ["Id"] };

        Assert.Contains(Errors(TableDesignLoader.CreateNew("people"), others), e => e.Message.Contains("already exists"));
        Assert.Contains(Errors(new TableDesign { Name = "Empty" }), e => e.Message.Contains("at least one column"));
    }

    [Fact]
    public void Validator_ChecksIdentityRules()
    {
        TableDesign design = TableDesignLoader.CreateNew("T");
        ColumnDesign text = design.AddColumn("Code");
        text.Identity = true;
        ColumnDesign second = design.AddColumn("Other");
        second.Type = Type("INT");
        second.Identity = true;
        second.AllowNull = true;
        second.Step = 0;

        List<DesignIssue> errors = Errors(design);

        Assert.Contains(errors, e => e.Message.Contains("whole-number"));
        Assert.Contains(errors, e => e.Message.Contains("only one identity"));
        Assert.Contains(errors, e => e.Message.Contains("step cannot be 0"));
        Assert.Contains(errors, e => e.Message.Contains("cannot allow nulls"));
    }

    [Fact]
    public void Validator_ChecksKeysAndIndexes()
    {
        TableDesign design = TableDesignLoader.CreateNew("T");
        design.Indexes.Add(new IndexDesign { Name = "IX", Columns = { "Missing" } });
        design.Indexes.Add(new IndexDesign { Name = "ix", Columns = { "Id", "ID" } });
        design.Indexes.Add(new IndexDesign { Name = "Empty" });
        design.ForeignKeys.Add(new ForeignKeyDesign { Name = "FK", Columns = { "Id" }, ParentTable = "Nowhere", ParentColumns = { "Id" } });
        design.ForeignKeys.Add(new ForeignKeyDesign { Name = "FK2", Columns = { "Id" }, ParentTable = "T", ParentColumns = { "Nope" } });

        List<DesignIssue> errors = Errors(design);

        Assert.Contains(errors, e => e.Message.Contains("'Missing', which does not exist"));
        Assert.Contains(errors, e => e.Message.Contains("more than one key or index"));
        Assert.Contains(errors, e => e.Message.Contains("more than once"));
        Assert.Contains(errors, e => e.Message.Contains("at least one column"));
        Assert.Contains(errors, e => e.Message.Contains("'Nowhere', which does not exist"));
        Assert.Contains(errors, e => e.Message.Contains("no column 'Nope'"));
    }

    [Fact]
    public void Validator_RejectsIdentityChangeOnSavedColumn()
    {
        using Database db = new Database();
        db.Execute("CREATE TABLE T (Id INT NOT NULL IDENTITY(1, 1), Code INT NOT NULL)");
        TableDesign design = TableDesignLoader.Load(db, "T");
        design.FindColumn("Code")!.Identity = true;

        Assert.Contains(Errors(design), e => e.Message.Contains("cannot be changed"));
    }

    [Fact]
    public void Design_RemoveColumn_PrunesIndexesAndKeys()
    {
        TableDesign design = TableDesignLoader.CreateNew("T");
        design.AddColumn("A");
        design.AddColumn("B");
        design.Indexes.Add(new IndexDesign { Name = "IX_A", Columns = { "A" } });
        design.Indexes.Add(new IndexDesign { Name = "IX_AB", Columns = { "A", "B" } });
        design.ForeignKeys.Add(new ForeignKeyDesign { Name = "FK_A", Columns = { "A" }, ParentTable = "P", ParentColumns = { "Id" } });

        IReadOnlyList<string> effects = design.RemoveColumn(design.FindColumn("A")!);

        Assert.Equal(3, effects.Count);
        Assert.Equal(["B"], Assert.Single(design.Indexes).Columns);
        Assert.Empty(design.ForeignKeys);
    }

    [Fact]
    public void Design_RenameColumn_UpdatesReferences()
    {
        TableDesign design = TableDesignLoader.CreateNew("T");
        design.AddColumn("A");
        design.Indexes.Add(new IndexDesign { Name = "IX", Columns = { "A" } });

        design.RenameColumn(design.FindColumn("A")!, "Z");

        Assert.Equal(["Z"], design.Indexes[0].Columns);
    }

    [Fact]
    public void Design_Reorder_OnlyForNewTables()
    {
        TableDesign design = TableDesignLoader.CreateNew("T");
        design.AddColumn("A");
        design.MoveColumn(1, 0);
        Assert.Equal(["A", "Id"], design.Columns.Select(c => c.Name));

        using Database db = new Database();
        db.Execute("CREATE TABLE S (Id INT NOT NULL, A INT NULL)");
        TableDesign saved = TableDesignLoader.Load(db, "S");

        Assert.False(saved.CanReorderColumns);
        Assert.Throws<InvalidOperationException>(() => saved.MoveColumn(1, 0));
        Assert.Throws<InvalidOperationException>(() => saved.AddColumn("X", 0));
        Assert.Equal("X", saved.AddColumn("X").Name);
    }

    [Fact]
    public void Design_SetPrimaryKey_NormalizesNullability()
    {
        TableDesign design = TableDesignLoader.CreateNew("T");
        ColumnDesign a = design.AddColumn("A");

        design.SetPrimaryKey([a]);

        Assert.False(a.AllowNull);
        Assert.False(design.Columns[0].IsPrimaryKey);
    }

    [Fact]
    public void Design_Clone_IsIndependent()
    {
        TableDesign design = TableDesignLoader.CreateNew("T");
        TableDesign copy = design.Clone();
        copy.Columns[0].Name = "Changed";
        copy.Indexes.Add(new IndexDesign { Name = "IX" });

        Assert.Equal("Id", design.Columns[0].Name);
        Assert.Empty(design.Indexes);
    }

    [Fact]
    public void Design_GeneratesUniqueNames()
    {
        TableDesign design = TableDesignLoader.CreateNew("T");
        design.AddColumn(design.NewColumnName());

        Assert.Equal("Column2", design.NewColumnName());
        Assert.Equal("IX_T", design.NewKeyName("IX_T"));
        design.Indexes.Add(new IndexDesign { Name = "IX_T" });
        Assert.Equal("IX_T_2", design.NewKeyName("IX_T"));
    }

    [Fact]
    public void Loader_ReadsKeysIndexesAndRelationships()
    {
        using Database db = new Database();
        db.Execute("CREATE TABLE P (Id INT NOT NULL IDENTITY(10, 5), CONSTRAINT PK_P PRIMARY KEY (Id))");
        db.Execute("""
            CREATE TABLE C (
                Id INT NOT NULL,
                PId INT NOT NULL,
                Code VARCHAR(20) NOT NULL DEFAULT 'x',
                CONSTRAINT PK_C PRIMARY KEY (Id),
                CONSTRAINT UQ_C_Code UNIQUE (Code),
                CONSTRAINT FK_C_P FOREIGN KEY (PId) REFERENCES P (Id) ON DELETE CASCADE)
            """);
        db.Execute("CREATE INDEX IX_C_PId ON C (PId)");

        TableDesign parent = TableDesignLoader.Load(db, "P");
        TableDesign child = TableDesignLoader.Load(db, "C");

        Assert.Equal((10, 5), (parent.Columns[0].Seed, parent.Columns[0].Step));
        Assert.Equal("PK_C", child.PrimaryKeyName);
        Assert.Contains(child.Indexes, i => i.Name == "UQ_C_Code" && i.IsUnique);
        Assert.Contains(child.Indexes, i => i.Name == "IX_C_PId" && !i.IsUnique);
        Assert.Equal(System.Data.Rule.Cascade, Assert.Single(child.ForeignKeys).DeleteRule);
        Assert.Equal("x", child.FindColumn("Code")!.Default);
        Assert.Equal(20, child.FindColumn("Code")!.Length);
    }

    [Fact]
    public void Impact_ReportsDataEffects()
    {
        using Database db = new Database();
        db.Execute("CREATE TABLE T (Id INT NOT NULL, Name VARCHAR(10) NULL, Note VARCHAR(10) NULL)");
        db.Execute("INSERT INTO T (Id, Name, Note) VALUES (1, 'abcdefgh', NULL)");
        TableDesign design = TableDesignLoader.Load(db, "T");
        design.RemoveColumn(design.FindColumn("Note")!);
        design.FindColumn("Name")!.Length = 3;
        design.FindColumn("Id")!.Type = Type("BIGINT");
        ColumnDesign required = design.AddColumn("Req");
        required.AllowNull = false;

        IReadOnlyList<DesignImpact> impacts = TableDesignApplier.Analyze(db, design);

        Assert.Contains(impacts, i => !i.IsBlocking && i.Message.Contains("'Note' will be deleted"));
        Assert.Contains(impacts, i => i.IsBlocking && i.Message.Contains("longer than 3"));
        Assert.Contains(impacts, i => !i.IsBlocking && i.Message.Contains("converted"));
        Assert.Contains(impacts, i => i.IsBlocking && i.Message.Contains("'Req'"));
    }

    [Fact]
    public void Impact_BlocksRequiredColumnWithNulls()
    {
        using Database db = new Database();
        db.Execute("CREATE TABLE T (Id INT NOT NULL, Name VARCHAR(10) NULL)");
        db.Execute("INSERT INTO T (Id) VALUES (1)");
        TableDesign design = TableDesignLoader.Load(db, "T");
        design.FindColumn("Name")!.AllowNull = false;

        Assert.Contains(TableDesignApplier.Analyze(db, design), i => i.IsBlocking && i.Message.Contains("no value"));
        Assert.Empty(TableDesignApplier.Analyze(db, TableDesignLoader.CreateNew("New")));
    }
}
