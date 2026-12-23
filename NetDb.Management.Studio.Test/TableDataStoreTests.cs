using NetDb.Management.Studio.TableData;
using Provident.Foundations.NetDb;

namespace NetDb.Management.Studio.Test;

public sealed class TableDataStoreTests
{
    private static Database Sample()
    {
        Database db = new Database();
        db.Execute("CREATE TABLE People (Id INT IDENTITY(1,1) PRIMARY KEY, Name VARCHAR(40) NOT NULL, Age INT NULL, Country VARCHAR(20) NOT NULL DEFAULT 'Canada', Active BIT NOT NULL DEFAULT 1)");
        db.Execute("INSERT INTO People (Name, Age) VALUES ('Ada', 36), ('Grace', NULL), ('Linus', 54)");
        return db;
    }

    [Fact]
    public void Columns_DescribeTheTable()
    {
        using Database db = Sample();
        TableDataStore store = new TableDataStore(db, "people");

        Assert.Equal("People", store.TableName);
        Assert.True(store.HasKey);
        Assert.Equal(["Id", "Name", "Age", "Country", "Active"], store.Columns.Select(c => c.Name));
        TableDataColumn id = store.Columns[0];
        Assert.True(id.Identity);
        Assert.True(id.IsPrimaryKey);
        Assert.False(id.IsEditable);
        Assert.False(store.Columns[1].AllowNull);
        Assert.True(store.Columns[2].AllowNull);
        Assert.True(store.Columns[3].HasDefault);
        Assert.Equal(typeof(string), store.Columns[1].ClrType);
    }

    [Fact]
    public void Load_ReturnsRowsInKeyOrder_WithNullsAsNull()
    {
        using Database db = Sample();
        TableDataStore store = new TableDataStore(db, "People");

        TableDataPage page = store.Load(0);

        Assert.Equal(3, page.Rows.Count);
        Assert.Equal(3, page.TotalRows);
        Assert.False(page.IsPartial);
        Assert.Equal("Ada", page.Rows[0][1]);
        Assert.Null(page.Rows[1][2]);
        Assert.Equal("Canada", page.Rows[2][3]);
    }

    [Fact]
    public void Load_WithALimit_ReportsThatTheTableHasMore()
    {
        using Database db = Sample();
        TableDataStore store = new TableDataStore(db, "People");

        TableDataPage page = store.Load(2);

        Assert.Equal(2, page.Rows.Count);
        Assert.Equal(3, page.TotalRows);
        Assert.True(page.IsPartial);
        Assert.Equal("Grace", page.Rows[1][1]);
    }

    [Fact]
    public void Insert_FillsIdentityAndDefaults()
    {
        using Database db = Sample();
        TableDataStore store = new TableDataStore(db, "People");

        object?[] stored = store.Insert([null, "Alan", 41, null, null]);

        Assert.Equal(4, stored[0]);
        Assert.Equal("Alan", stored[1]);
        Assert.Equal(41, stored[2]);
        Assert.Equal("Canada", stored[3]);
        Assert.Equal(true, stored[4]);
        Assert.Equal(4L, Convert.ToInt64(db.Scalar("SELECT COUNT(*) FROM People")));
    }

    [Fact]
    public void Insert_AnExplicitNull_IsStoredAsNull()
    {
        using Database db = Sample();
        TableDataStore store = new TableData.TableDataStore(db, "People");

        object?[] stored = store.Insert([null, "Alan", null, "Peru", false]);

        Assert.Null(stored[2]);
        Assert.Equal("Peru", stored[3]);
        Assert.Equal(false, stored[4]);
    }

    [Fact]
    public void Insert_ARequiredYesNoWithoutADefault_IsAddedAsNo()
    {
        using Database db = Sample();
        db.Execute("CREATE TABLE Flags (Id INT PRIMARY KEY, Label VARCHAR(10) NULL, Done BIT NOT NULL)");
        TableDataStore store = new TableDataStore(db, "Flags");

        object?[] stored = store.Insert([1, "x", null]);

        Assert.Equal(false, stored[2]);
    }

    [Fact]
    public void Insert_ThatBreaksARule_ThrowsAndAddsNothing()
    {
        using Database db = Sample();
        TableDataStore store = new TableDataStore(db, "People");

        Assert.ThrowsAny<Exception>(() => store.Insert([null, null, 1, null, null]));

        Assert.Equal(3L, Convert.ToInt64(db.Scalar("SELECT COUNT(*) FROM People")));
    }

    [Fact]
    public void Update_ChangesOnlyTheEditedColumns()
    {
        using Database db = Sample();
        TableDataStore store = new TableDataStore(db, "People");
        object?[] ada = store.Load(0).Rows[0];

        object?[] stored = store.Update(ada, [ada[0], "Ada Lovelace", ada[2], ada[3], ada[4]]);

        Assert.Equal("Ada Lovelace", stored[1]);
        Assert.Equal(36, stored[2]);
        Assert.Equal("Ada Lovelace", db.Scalar("SELECT Name FROM People WHERE Id = 1"));
    }

    [Fact]
    public void Update_CanSetAValueToNull_AndBack()
    {
        using Database db = Sample();
        TableDataStore store = new TableDataStore(db, "People");
        object?[] ada = store.Load(0).Rows[0];

        object?[] cleared = store.Update(ada, [ada[0], ada[1], null, ada[3], ada[4]]);
        object?[] restored = store.Update(cleared, [cleared[0], cleared[1], 40, cleared[3], cleared[4]]);

        Assert.Null(cleared[2]);
        Assert.Equal(40, restored[2]);
    }

    [Fact]
    public void Update_WithNothingChanged_DoesNotTouchTheTable()
    {
        using Database db = Sample();
        TableDataStore store = new TableDataStore(db, "People");
        object?[] ada = store.Load(0).Rows[0];

        object?[] stored = store.Update(ada, (object?[])ada.Clone());

        Assert.Same(ada, stored);
    }

    [Fact]
    public void Update_OfARowThatWasDeleted_Throws()
    {
        using Database db = Sample();
        TableDataStore store = new TableDataStore(db, "People");
        object?[] ada = store.Load(0).Rows[0];
        db.Execute("DELETE FROM People WHERE Id = 1");

        var error = Assert.Throws<InvalidOperationException>(() => store.Update(ada, [ada[0], "Ada L", ada[2], ada[3], ada[4]]));

        Assert.Contains("no longer exists", error.Message);
    }

    [Fact]
    public void Update_ThatBreaksARule_ThrowsAndKeepsTheRow()
    {
        using Database db = Sample();
        TableDataStore store = new TableDataStore(db, "People");
        object?[] ada = store.Load(0).Rows[0];

        Assert.ThrowsAny<Exception>(() => store.Update(ada, [ada[0], null, ada[2], ada[3], ada[4]]));

        Assert.Equal("Ada", db.Scalar("SELECT Name FROM People WHERE Id = 1"));
    }

    [Fact]
    public void Delete_RemovesTheRows_InOneStep()
    {
        using Database db = Sample();
        TableDataStore store = new TableDataStore(db, "People");
        IReadOnlyList<object?[]> rows = store.Load(0).Rows;

        int deleted = store.Delete([rows[0], rows[2]]);

        Assert.Equal(2, deleted);
        Assert.Equal("Grace", db.Scalar("SELECT Name FROM People"));
    }

    [Fact]
    public void Delete_OfNothing_DoesNothing()
    {
        using Database db = Sample();
        TableDataStore store = new TableDataStore(db, "People");

        Assert.Equal(0, store.Delete([]));
    }

    [Fact]
    public void Delete_BlockedByARelationship_ThrowsAndDeletesNothing()
    {
        using Database db = Sample();
        db.Execute("CREATE TABLE Orders (Id INT PRIMARY KEY, PersonId INT NOT NULL REFERENCES People (Id))");
        db.Execute("INSERT INTO Orders VALUES (1, 1)");
        TableDataStore store = new TableDataStore(db, "People");
        IReadOnlyList<object?[]> rows = store.Load(0).Rows;

        Assert.ThrowsAny<Exception>(() => store.Delete([rows[1], rows[0]]));

        Assert.Equal(3L, Convert.ToInt64(db.Scalar("SELECT COUNT(*) FROM People")));
    }

    [Fact]
    public void TableWithoutAKey_CanEditARowThatIsUnique()
    {
        using Database db = new Database();
        db.Execute("CREATE TABLE Notes (Title VARCHAR(20), Body VARCHAR(50) NULL)");
        db.Execute("INSERT INTO Notes VALUES ('a', NULL), ('b', 'text')");
        TableDataStore store = new TableDataStore(db, "Notes");
        IReadOnlyList<object?[]> rows = store.Load(0).Rows;

        Assert.False(store.HasKey);
        store.Update(rows[0], ["a", "now has text"]);
        store.Delete([rows[1]]);

        Assert.Equal("now has text", db.Scalar("SELECT Body FROM Notes WHERE Title = 'a'"));
        Assert.Equal(1L, Convert.ToInt64(db.Scalar("SELECT COUNT(*) FROM Notes")));
    }

    [Fact]
    public void TableWithoutAKey_RefusesToChangeOneOfTwoIdenticalRows()
    {
        using Database db = new Database();
        db.Execute("CREATE TABLE Notes (Title VARCHAR(20), Body VARCHAR(50) NULL)");
        db.Execute("INSERT INTO Notes VALUES ('same', NULL), ('same', NULL)");
        TableDataStore store = new TableDataStore(db, "Notes");
        object?[] first = store.Load(0).Rows[0];

        var update = Assert.Throws<InvalidOperationException>(() => store.Update(first, ["changed", null]));
        var delete = Assert.Throws<InvalidOperationException>(() => store.Delete([first]));

        Assert.Contains("identical", update.Message);
        Assert.Contains("identical", delete.Message);
        Assert.Equal(2L, Convert.ToInt64(db.Scalar("SELECT COUNT(*) FROM Notes WHERE Title = 'same'")));
    }

    [Fact]
    public void ManyTypes_RoundTripThroughInsertAndUpdate()
    {
        using Database db = new Database();
        db.Execute("CREATE TABLE Kinds (Id INT PRIMARY KEY, Price DECIMAL, Ratio DOUBLE PRECISION, Born DATE, At DATETIME, Local TIME, Ref UNIQUEIDENTIFIER, Flag BIT)");
        TableDataStore store = new TableDataStore(db, "Kinds");
        Guid guid = Guid.NewGuid();
        DateTime stamp = new DateTime(2026, 5, 17, 13, 45, 12, DateTimeKind.Unspecified);

        object?[] stored = store.Insert([1, 12.50m, 0.25, new DateOnly(2001, 2, 3), stamp, new Provident.Foundations.Common.Time(7, 30, 0), guid, true]);
        object?[] changed = store.Update(stored, [1, 99.99m, 0.5, new DateOnly(2002, 3, 4), stamp.AddHours(1), stored[5], guid, false]);

        Assert.Equal(12.50m, stored[1]);
        Assert.Equal(guid, stored[6]);
        Assert.Equal(99.99m, changed[1]);
        Assert.Equal(new DateOnly(2002, 3, 4), changed[3]);
        Assert.Equal(stamp.AddHours(1), changed[4]);
        Assert.Equal(false, changed[7]);
    }
}

public sealed class CellValueTextTests
{
    [Theory]
    [InlineData(typeof(int), "42", 42)]
    [InlineData(typeof(long), " -7 ", -7L)]
    [InlineData(typeof(decimal), "12.5", 12.5)]
    [InlineData(typeof(bool), "yes", true)]
    [InlineData(typeof(bool), "0", false)]
    public void TryParse_ReadsValidText(Type type, string text, object expected)
    {
        Assert.True(CellValueText.TryParse(type, text, out object? value, out string? error));
        Assert.Null(error);
        Assert.Equal(Convert.ChangeType(expected, type, System.Globalization.CultureInfo.InvariantCulture), value);
    }

    [Theory]
    [InlineData(typeof(int), "4.5")]
    [InlineData(typeof(int), "abc")]
    [InlineData(typeof(byte), "300")]
    [InlineData(typeof(bool), "maybe")]
    [InlineData(typeof(Guid), "nope")]
    [InlineData(typeof(DateTime), "not a date")]
    [InlineData(typeof(double), "NaN")]
    public void TryParse_RejectsInvalidText_WithAMessage(Type type, string text)
    {
        Assert.False(CellValueText.TryParse(type, text, out object? value, out string? error));
        Assert.Null(value);
        Assert.Contains(text, error);
    }

    [Fact]
    public void TryParse_EmptyIsNull_ExceptForText()
    {
        Assert.True(CellValueText.TryParse(typeof(int), "  ", out object? number, out _));
        Assert.Null(number);
        Assert.True(CellValueText.TryParse(typeof(string), string.Empty, out object? text, out _));
        Assert.Equal(string.Empty, text);
    }

    [Fact]
    public void Format_AndParse_RoundTrip()
    {
        object[] samples =
        [
            new DateTime(2026, 1, 2, 3, 4, 5), new DateOnly(2026, 1, 2), new Provident.Foundations.Common.Time(3, 4, 5),
            Guid.NewGuid(), 1.5d, 2.25f, 12.340m, true, 123456789012L,
        ];
        foreach (object sample in samples)
        {
            Assert.True(CellValueText.TryParse(sample.GetType(), CellValueText.Format(sample), out object? parsed, out string? error), error);
            Assert.True(CellValueText.AreEqual(sample, parsed), $"{sample.GetType().Name}: {CellValueText.Format(sample)}");
        }
    }

    [Fact]
    public void AreEqual_TreatsNullAndDbNullAlike()
    {
        Assert.True(CellValueText.AreEqual(null, DBNull.Value));
        Assert.False(CellValueText.AreEqual(null, 0));
        Assert.True(CellValueText.AreEqual(new byte[] { 1, 2 }, new byte[] { 1, 2 }));
    }
}
