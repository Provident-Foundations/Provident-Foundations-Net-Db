using System.Data;
using NetDb.Management.Studio.TableDesigner;
using Provident.Foundations.NetDb;

namespace NetDb.Management.Studio.Test;

public sealed class TableDesignScriptTests
{
    private static SqlTypeInfo Type(string name) => TypeCatalog.Find(name)!;

    private static TableDesign Save(Database db, TableDesign design)
    {
        Assert.False(TableDesignValidator.HasErrors(TableDesignValidator.Validate(design, Others(db, design))),
            string.Join("; ", TableDesignValidator.Validate(design, Others(db, design)).Select(i => i.Message)));
        Assert.True(TableDesignApplier.Apply(db, design));
        return TableDesignLoader.Load(db, design.Name);
    }

    private static Dictionary<string, IReadOnlyList<string>> Others(Database db, TableDesign design)
    {
        Dictionary<string, IReadOnlyList<string>> result = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase);
        foreach (string name in db.TableNames)
        {
            if (!name.Equals(design.Original?.Name ?? design.Name, StringComparison.OrdinalIgnoreCase))
            {
                result[name] = TableDesignLoader.Load(db, name).Columns.Select(c => c.Name).ToList();
            }
        }

        return result;
    }

    private static TableDesign NewPeople(Database db)
    {
        TableDesign design = TableDesignLoader.CreateNew("People");
        ColumnDesign name = design.AddColumn("Name");
        name.Length = 50;
        name.AllowNull = false;
        name.Description = "Full name";
        ColumnDesign age = design.AddColumn("Age");
        age.Type = Type("INT");
        age.Default = "18";
        design.Description = "People table";
        return Save(db, design);
    }

    [Fact]
    public void NewTable_RoundTrips()
    {
        using Database db = new Database();
        TableDesign saved = NewPeople(db);

        Assert.Equal(["Id", "Name", "Age"], saved.Columns.Select(c => c.Name));
        Assert.True(saved.Columns[0].Identity);
        Assert.True(saved.Columns[0].IsPrimaryKey);
        Assert.Equal(50, saved.Columns[1].Length);
        Assert.False(saved.Columns[1].AllowNull);
        Assert.Equal("Full name", saved.Columns[1].Description);
        Assert.Equal("18", saved.Columns[2].Default);
        Assert.Equal("People table", saved.Description);
        Assert.False(saved.CanReorderColumns);
    }

    [Fact]
    public void GeneratedScript_CarriesDescriptions()
    {
        using Database db = new Database();
        NewPeople(db);

        string script = TableScriptGenerator.Generate(db, "People");
        using Database copy = new Database();
        copy.Execute(script);

        Assert.Equal("People table", copy.GetDescription("People"));
        Assert.Equal("Full name", copy.GetDescription("People", "Name"));
    }

    [Fact]
    public void TypeCatalog_FindsTypesByEitherNaming()
    {
        Assert.Equal("BIGINT", TypeCatalog.Find("Int64")!.SqlName);
        Assert.Equal("BIT", TypeCatalog.Find("Boolean  (Yes/No)")!.SqlName);
        Assert.Equal("VARCHAR", TypeCatalog.Find("string")!.SqlName);
        Assert.All(TypeCatalog.All, t => Assert.Same(t, TypeCatalog.Find(t.DisplayNameFor(TypeNaming.DotNet))));
        Assert.All(TypeCatalog.All, t => Assert.Same(t, TypeCatalog.Find(t.DisplayNameFor(TypeNaming.Sql))));
    }

    [Fact]
    public void UnchangedSavedTable_HasNoScript()
    {
        using Database db = new Database();
        TableDesign saved = NewPeople(db);

        Assert.Empty(TableDesignScriptBuilder.Statements(saved));
        Assert.False(TableDesignScriptBuilder.HasChanges(saved));
        Assert.True(TableDesignScriptBuilder.HasChanges(TableDesignLoader.CreateNew("T")));
    }

    [Fact]
    public void Edit_RenameDropAddRetype()
    {
        using Database db = new Database();
        TableDesign design = NewPeople(db);
        design.RenameColumn(design.FindColumn("Name")!, "FullName");
        design.RemoveColumn(design.FindColumn("Age")!);
        ColumnDesign born = design.AddColumn("Born");
        born.Type = Type("DATE");
        design.FindColumn("FullName")!.Length = 80;

        TableDesign saved = Save(db, design);

        Assert.Equal(["Id", "FullName", "Born"], saved.Columns.Select(c => c.Name));
        Assert.Equal(80, saved.Columns[1].Length);
        Assert.Equal("Full name", saved.Columns[1].Description);
        Assert.Equal("DATE", saved.Columns[2].Type.SqlName);
    }

    [Fact]
    public void Edit_NullabilityAndDefaults()
    {
        using Database db = new Database();
        TableDesign design = NewPeople(db);
        design.FindColumn("Name")!.AllowNull = true;
        design.FindColumn("Age")!.AllowNull = false;
        design.FindColumn("Age")!.Default = "21";
        design.FindColumn("Name")!.Default = "Anon";

        TableDesign saved = Save(db, design);

        Assert.True(saved.FindColumn("Name")!.AllowNull);
        Assert.False(saved.FindColumn("Age")!.AllowNull);
        Assert.Equal("21", saved.FindColumn("Age")!.Default);
        Assert.Equal("Anon", saved.FindColumn("Name")!.Default);

        saved.FindColumn("Age")!.Default = null;
        TableDesign cleared = Save(db, saved);
        Assert.Null(cleared.FindColumn("Age")!.Default);
    }

    [Fact]
    public void Edit_RenameSwap_UsesTemporaryNames()
    {
        using Database db = new Database();
        TableDesign design = NewPeople(db);
        ColumnDesign a = design.AddColumn("A");
        ColumnDesign b = design.AddColumn("B");
        TableDesign saved = Save(db, design);

        saved.RenameColumn(saved.FindColumn("A")!, "B");
        saved.RenameColumn(saved.Columns.Last(c => c.OriginalName == "B"), "A");
        TableDesign after = Save(db, saved);

        Assert.Equal(["Id", "Name", "Age", "B", "A"], after.Columns.Select(c => c.Name));
    }

    [Fact]
    public void Edit_RenameTable()
    {
        using Database db = new Database();
        TableDesign design = NewPeople(db);
        design.Name = "Persons";

        TableDesign saved = Save(db, design);

        Assert.Equal("Persons", saved.Name);
        Assert.Equal("People table", saved.Description);
        Assert.DoesNotContain(db.TableNames, n => n.Equals("People", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Edit_IndexesPrimaryKeyAndDescriptions()
    {
        using Database db = new Database();
        TableDesign design = NewPeople(db);
        design.Indexes.Add(new IndexDesign { Name = "IX_Name", Columns = { "Name" } });
        design.Indexes.Add(new IndexDesign { Name = "UQ_Age", IsUnique = true, Columns = { "Age" } });
        TableDesign saved = Save(db, design);

        Assert.Contains(saved.Indexes, i => i.Name == "IX_Name" && !i.IsUnique);
        Assert.Contains(saved.Indexes, i => i.Name == "UQ_Age" && i.IsUnique);

        saved.Indexes.RemoveAll(i => i.Name == "IX_Name");
        saved.Indexes.First(i => i.Name == "UQ_Age").IsUnique = false;
        saved.FindColumn("Name")!.IsPrimaryKey = true;
        saved.FindColumn("Id")!.IsPrimaryKey = false;
        saved.FindColumn("Age")!.Description = "Years";
        saved.Description = null;
        TableDesign again = Save(db, saved);

        Assert.DoesNotContain(again.Indexes, i => i.Name == "IX_Name");
        Assert.Contains(again.Indexes, i => i.Name == "UQ_Age" && !i.IsUnique);
        Assert.Equal(["Name"], again.PrimaryKeyColumns.Select(c => c.Name));
        Assert.Equal("Years", again.FindColumn("Age")!.Description);
        Assert.True(string.IsNullOrEmpty(again.Description));
    }

    [Fact]
    public void Edit_ForeignKey_AddAndDrop()
    {
        using Database db = new Database();
        NewPeople(db);
        TableDesign orders = TableDesignLoader.CreateNew("Orders");
        ColumnDesign person = orders.AddColumn("PersonId");
        person.Type = Type("INT");
        orders.ForeignKeys.Add(new ForeignKeyDesign
        {
            Name = "FK_Orders_People",
            Columns = { "PersonId" },
            ParentTable = "People",
            ParentColumns = { "Id" },
            DeleteRule = Rule.Cascade,
        });
        TableDesign saved = Save(db, orders);

        ForeignKeyDesign key = Assert.Single(saved.ForeignKeys);
        Assert.Equal("People", key.ParentTable);
        Assert.Equal(Rule.Cascade, key.DeleteRule);

        saved.ForeignKeys.Clear();
        TableDesign dropped = Save(db, saved);
        Assert.Empty(dropped.ForeignKeys);
    }

    [Fact]
    public void Edit_RetypeKeyedColumn_RebuildsIndex()
    {
        using Database db = new Database();
        TableDesign design = NewPeople(db);
        design.Indexes.Add(new IndexDesign { Name = "IX_Age", Columns = { "Age" } });
        TableDesign saved = Save(db, design);

        saved.FindColumn("Age")!.Type = Type("BIGINT");
        TableDesign after = Save(db, saved);

        Assert.Equal("BIGINT", after.FindColumn("Age")!.Type.SqlName);
        Assert.Equal("18", after.FindColumn("Age")!.Default);
        Assert.Contains(after.Indexes, i => i.Name == "IX_Age");
    }

    [Fact]
    public void Edit_DataIsKept()
    {
        using Database db = new Database();
        TableDesign design = NewPeople(db);
        db.Execute("INSERT INTO People (Name, Age) VALUES ('Ann', 30)");
        design.RenameColumn(design.FindColumn("Name")!, "FullName");
        design.FindColumn("Age")!.Type = Type("BIGINT");
        ColumnDesign nick = design.AddColumn("Nick");
        nick.Default = "none";

        Save(db, design);

        DataTable table = db.Query("SELECT FullName, Age FROM People");
        Assert.Equal("Ann", table.Rows[0]["FullName"]);
        Assert.Equal(30L, Convert.ToInt64(table.Rows[0]["Age"]));
    }

    [Fact]
    public void Script_QuotesNames()
    {
        TableDesign design = TableDesignLoader.CreateNew("My Table");
        design.AddColumn("First Name").Description = "It's";

        string script = TableDesignScriptBuilder.Build(design);

        Assert.Contains("[My Table]", script);
        Assert.Contains("[First Name]", script);
        Assert.Contains("'It''s'", script);
    }

    [Fact]
    public void Apply_FailureLeavesTableUnchanged()
    {
        using Database db = new Database();
        TableDesign design = NewPeople(db);
        design.FindColumn("Age")!.Description = "Years";
        design.Indexes.Add(new IndexDesign { Name = "IX_Missing", Columns = { "Nope" } });

        Assert.ThrowsAny<Exception>(() => TableDesignApplier.Apply(db, design));

        TableDesign reloaded = TableDesignLoader.Load(db, "People");
        Assert.Null(reloaded.FindColumn("Age")!.Description);
        Assert.Empty(reloaded.Indexes);
    }
}
