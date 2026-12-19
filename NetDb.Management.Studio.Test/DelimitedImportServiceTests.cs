using System.Text;
using NetDb.Management.Studio.Importing;
using Provident.Foundations.NetDb;

namespace NetDb.Management.Studio.Test;

public sealed class DelimitedImportServiceTests
{
    private sealed class InputFile : IDisposable
    {
        public string Path
        {
            get;
        }
        public InputFile(string text, string extension = ".csv", bool bom = false)
        {
            Path = System.IO.Path.Combine(Environment.CurrentDirectory, $"import-test-{Guid.NewGuid():N}{extension}");
            File.WriteAllText(Path, text, new UTF8Encoding(bom));
        }
        public void Dispose() => File.Delete(Path);
    }

    [Fact]
    public void Preview_HandlesBomQuotedFieldsNewlinesAndEscapedQuotes()
    {
        using InputFile file = new InputFile("Name,Note\r\nAda,\"hello,\r\n\"\"world\"\"\"\r\nBob,x\r\n", bom: true);
        ImportPreview preview = DelimitedImportService.Preview(file.Path, true);
        Assert.Equal(new[] { "Name", "Note" }, preview.Headers);
        Assert.Equal(new[] { "Ada", "hello,\r\n\"world\"" }, preview.Rows[0]);
        Assert.Equal(new[] { "Bob", "x" }, preview.Rows[1]);
    }

    [Fact]
    public void Preview_IsLimitedAndHeaderlessTsvIncludesFirstRow()
    {
        using InputFile file = new InputFile("a\t1\nb\t2\nc\t3\nd\t4\ne\t5\nf\t6", ".tsv");
        ImportPreview preview = DelimitedImportService.Preview(file.Path, false);
        Assert.Equal(new[] { "Column1", "Column2" }, preview.Headers);
        Assert.Equal(5, preview.Rows.Count);
        Assert.Equal(new[] { "a", "1" }, preview.Rows[0]);
        Assert.Equal(6, DelimitedImportService.ReadRows(file.Path, false).Count());
    }

    [Fact]
    public void TextSource_UsesSelectedDelimiter()
    {
        using InputFile file = new InputFile("Name;City\nAda;London", ".txt");
        using DelimitedSource source = new DelimitedSource(file.Path, true, CancellationToken.None, ';');
        Assert.Equal(new[] { "Name", "City" }, source.Headers);
        Assert.Equal(new[] { "Ada", "London" }, source.ReadRow());
        Assert.Null(source.ReadRow());
    }

    [Theory]
    [InlineData("A,a\n1,2")]
    [InlineData("A,\n1,2")]
    [InlineData("A,B\n1")]
    [InlineData("A,B\n1,\"unfinished")]
    [InlineData("A,B\n1,\"x\"oops")]
    [InlineData("A,B\n1,un\"quoted")]
    public void BadInput_Throws(string text)
    {
        using InputFile file = new InputFile(text);
        Assert.Throws<FormatException>(() => DelimitedImportService.ReadRows(file.Path, true).ToArray());
    }

    [Theory]
    [InlineData("A,,C\n1,2,3", "Field header 2 is missing")]
    [InlineData("A,B,\n1,2,3", "Field header 3 is missing")]
    [InlineData("A,B,a\n1,2,3", "Field header 'a' in column 3 duplicates column 1")]
    public void MissingOrDuplicateHeaders_ReportTheColumn(string text, string expected)
    {
        using InputFile file = new InputFile(text, ".txt");
        var ex = Assert.Throws<FormatException>(() => new DelimitedSource(file.Path, true, CancellationToken.None));
        Assert.Contains(expected, ex.Message);
    }

    [Fact]
    public async Task Create_ImportsTypedValues()
    {
        using InputFile file = new InputFile("Person,Age\nAda,36\nGrace,\n");
        using Database db = new Database();
        int count = await DelimitedImportService.CreateAsync(db, file.Path, true, "People",
            [new("Name", "VARCHAR", false, 40), new("Age", "INT")], [new(0, "Name"), new(1, "Age")]);
        Assert.Equal(2, count);
        Assert.Equal("Ada", db.Scalar("SELECT Name FROM People WHERE Age = 36"));
        Assert.Equal(1L, Convert.ToInt64(db.Scalar("SELECT COUNT(*) FROM People WHERE Age IS NULL")));
    }

    [Fact]
    public async Task Append_UsesDefaultsAndIdentity()
    {
        using InputFile file = new InputFile("Name\nAda\nGrace");
        using Database db = new Database();
        db.Execute("CREATE TABLE People (Id INT IDENTITY(1,1) PRIMARY KEY, Name VARCHAR(40) NOT NULL, Country VARCHAR(20) NOT NULL DEFAULT 'Canada')");
        Assert.Equal(2, await DelimitedImportService.AppendAsync(db, file.Path, true, "People", [new(0, "Name")]));
        Assert.Equal(2L, Convert.ToInt64(db.Scalar("SELECT COUNT(*) FROM People WHERE Country = 'Canada'")));
    }

    [Theory]
    [InlineData("Name,Age\nAda,36\nGrace,wrong")]
    [InlineData("Name,Age\nAda,36\nGrace")]
    public async Task Append_FailureRollsBackEarlierRows(string text)
    {
        using InputFile file = new InputFile(text);
        using Database db = new Database();
        db.Execute("CREATE TABLE People (Name VARCHAR(40) NOT NULL, Age INT)");
        await Assert.ThrowsAsync<FormatException>(() => DelimitedImportService.AppendAsync(db, file.Path, true, "People", [new(0, "Name"), new(1, "Age")]));
        Assert.Equal(0L, Convert.ToInt64(db.Scalar("SELECT COUNT(*) FROM People")));
    }

    [Fact]
    public async Task Create_FailureRollsBackTable()
    {
        using InputFile file = new InputFile("Name,Age\nAda,36\nGrace,nope");
        using Database db = new Database();
        await Assert.ThrowsAsync<FormatException>(() => DelimitedImportService.CreateAsync(db, file.Path, true, "People",
            [new("Name", "VARCHAR"), new("Age", "INT")], [new(0, "Name"), new(1, "Age")]));
        Assert.DoesNotContain("People", db.TableNames);
    }

    [Fact]
    public async Task ProviderRows_ImportWithoutAFile()
    {
        using Database db = new Database();
        int count = await DelimitedImportService.CreateAsync(db, ["name", "age"],
            _ => new[] { new[] { "Ada", "36" }, new[] { "Grace", "40" } }, "People",
            [new("Name", "VARCHAR"), new("Age", "INT")], [new(0, "Name"), new(1, "Age")]);
        Assert.Equal(2, count);
        Assert.Equal("Ada", db.Scalar("SELECT Name FROM People WHERE Age = 36"));
    }

    [Fact]
    public async Task ProviderFailureAndDatabaseConstraintFailure_RollBack()
    {
        using Database db = new Database();
        db.Execute("CREATE TABLE People (Id INT PRIMARY KEY)");
        await Assert.ThrowsAnyAsync<Exception>(() => DelimitedImportService.AppendAsync(db, ["Id"],
            _ => new[] { new[] { "1" }, new[] { "1" } }, "People", [new(0, "Id")]));
        Assert.Equal(0L, Convert.ToInt64(db.Scalar("SELECT COUNT(*) FROM People")));
        await Assert.ThrowsAsync<FormatException>(() => DelimitedImportService.AppendAsync(db, ["Id"],
            _ => new[] { new[] { "2" }, Array.Empty<string>() }, "People", [new(0, "Id")]));
        Assert.Equal(0L, Convert.ToInt64(db.Scalar("SELECT COUNT(*) FROM People")));
    }

    [Fact]
    public async Task CancellationAfterFirstRow_RollsBack()
    {
        using Database db = new Database();
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        db.Execute("CREATE TABLE People (Id INT PRIMARY KEY)");
        IEnumerable<string[]> Rows(CancellationToken token)
        {
            yield return ["1"];
            cancellation.Cancel();
            yield return ["2"];
        }
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => DelimitedImportService.AppendAsync(
            db, ["Id"], Rows, "People", [new(0, "Id")], cancellation.Token));
        Assert.Equal(0L, Convert.ToInt64(db.Scalar("SELECT COUNT(*) FROM People")));
    }

    [Fact]
    public async Task InvalidMappingsAndCancellation_DoNotModifyDatabase()
    {
        using InputFile file = new InputFile("Name\nAda");
        using Database db = new Database();
        db.Execute("CREATE TABLE People (Name VARCHAR(40) NOT NULL, Age INT NOT NULL)");
        await Assert.ThrowsAsync<ArgumentException>(() => DelimitedImportService.AppendAsync(db, file.Path, true, "People", [new(0, "Name")]));
        using CancellationTokenSource cancelled = new CancellationTokenSource();
        cancelled.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => DelimitedImportService.AppendAsync(db, file.Path, true, "People", [new(0, "Name")], cancelled.Token));
        Assert.Equal(0L, Convert.ToInt64(db.Scalar("SELECT COUNT(*) FROM People")));
    }
}
