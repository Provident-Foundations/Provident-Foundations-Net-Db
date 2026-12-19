using System.IO.Compression;
using System.Text;
using NetDb.Management.Studio.Importing;

namespace NetDb.Management.Studio.Test;

public sealed class XlsxImportReaderTests
{
    private const string Main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private const string R = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private const string P = "http://schemas.openxmlformats.org/package/2006/relationships";
    private const string C = "http://schemas.openxmlformats.org/package/2006/content-types";
    private const string Sheet = """
        <worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"><sheetData>
          <row r="1"><c r="A1" t="s"><v>0</v></c><c r="C1" t="inlineStr"><is><r><t>Last</t></r><r><t xml:space="preserve"> name</t></r></is></c></row>
          <row r="3"><c r="B3"><v>0042.50</v></c><c r="C3" t="b"><v>1</v></c><c r="D3" t="str"><f>1+1</f><v>cached</v></c><c r="F3"><f>TODAY()</f><v>45292</v></c></row>
          <row r="4" />
        </sheetData></worksheet>
        """;

    internal sealed class WorkbookFile : IDisposable
    {
        public string Path { get; } = System.IO.Path.Combine(Environment.CurrentDirectory, $"xlsx-test-{Guid.NewGuid():N}.xlsx");
        public WorkbookFile(string sheet = Sheet, string target = "../worksheets/data.xml", string? shared = null, string? contentType = null, string? rootTarget = null)
        {
            using var zip = ZipFile.Open(Path, ZipArchiveMode.Create);
            Add(zip, "[Content_Types].xml", $"<Types xmlns=\"{C}\"><Override PartName=\"/xl/book/workbook.xml\" ContentType=\"{contentType ?? "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"}\"/></Types>");
            Add(zip, "_rels/.rels", $"<Relationships xmlns=\"{P}\"><Relationship Id=\"root\" Type=\"{R}/officeDocument\" Target=\"{rootTarget ?? "xl/book/workbook.xml"}\"/></Relationships>");
            Add(zip, "xl/book/workbook.xml", $"<workbook xmlns=\"{Main}\" xmlns:r=\"{R}\"><sheets><sheet name=\"Names &amp; More\" sheetId=\"9\" r:id=\"rId2\"/><sheet name=\"Second\" sheetId=\"7\" r:id=\"rId3\"/></sheets></workbook>");
            Add(zip, "xl/book/_rels/workbook.xml.rels", $"<Relationships xmlns=\"{P}\"><Relationship Id=\"rId2\" Type=\"{R}/worksheet\" Target=\"{target}\"/><Relationship Id=\"rId3\" Type=\"{R}/worksheet\" Target=\"/xl/worksheets/other.xml\"/><Relationship Id=\"s\" Type=\"{R}/sharedStrings\" Target=\"../strings.xml\"/></Relationships>");
            Add(zip, "xl/worksheets/data.xml", sheet);
            Add(zip, "xl/worksheets/other.xml", $"<worksheet xmlns=\"{Main}\"><sheetData/></worksheet>");
            Add(zip, "xl/strings.xml", shared ?? $"<sst xmlns=\"{Main}\"><si><r><t xml:space=\"preserve\"> First </t></r><r><t>value</t></r><rPh><t>ignored</t></rPh></si></sst>");
        }
        private static void Add(ZipArchive zip, string name, string text)
        {
            using StreamWriter writer = new StreamWriter(zip.CreateEntry(name).Open(), new UTF8Encoding(false));
            writer.Write(text);
        }
        public void Dispose() => File.Delete(Path);
    }

    [Fact]
    public void ReadsRelationshipsNamesSparseCellsAndCachedValues()
    {
        using WorkbookFile file = new WorkbookFile();
        var sheets = XlsxImportReader.GetSheets(file.Path);
        Assert.Equal(new[] { "Names & More", "Second" }, sheets.Select(s => s.Name));
        Assert.Equal("xl/worksheets/data.xml", sheets[0].PartPath);
        var rows = XlsxImportReader.ReadRows(file.Path, sheets[0], CancellationToken.None).ToArray();
        Assert.Equal(3, rows.Length);
        Assert.Equal(new[] { " First value", "", "Last name" }, rows[0]);
        Assert.Equal(new[] { "", "0042.50", "1", "cached", "", "45292" }, rows[1]);
        Assert.Empty(rows[2]);
        Assert.Empty(XlsxImportReader.ReadRows(file.Path, sheets[1], CancellationToken.None));
        Assert.Equal(sheets, XlsxImportReader.GetSheets(file.Path));
    }

    [Fact]
    public void RejectsUnknownDescriptorAndHonorsCancellation()
    {
        using WorkbookFile file = new WorkbookFile();
        var sheet = XlsxImportReader.GetSheets(file.Path)[0];
        Assert.Throws<InvalidDataException>(() => XlsxImportReader.ReadRows(file.Path, sheet with { PartPath = "elsewhere" }, CancellationToken.None).ToArray());
        using CancellationTokenSource cts = new CancellationTokenSource();
        using var rows = XlsxImportReader.ReadRows(file.Path, sheet, cts.Token).GetEnumerator();
        Assert.True(rows.MoveNext());
        cts.Cancel();
        Assert.ThrowsAny<OperationCanceledException>(() => rows.MoveNext());
    }

    [Fact]
    public void FormulaWithoutCachedValueIsEmpty()
    {
        using WorkbookFile file = new WorkbookFile(sheet: $"<worksheet xmlns=\"{Main}\"><sheetData><row><c t=\"b\"><f>TRUE()</f></c></row></sheetData></worksheet>");
        var sheet = XlsxImportReader.GetSheets(file.Path)[0];
        Assert.Equal(new[] { "" }, XlsxImportReader.ReadRows(file.Path, sheet, CancellationToken.None).Single());
    }

    [Theory]
    [InlineData("../../outside.xml")]
    [InlineData("%2e%2e/outside.xml")]
    [InlineData("http://example.test/x.xml")]
    public void RejectsUnsafeRelationshipTargets(string target)
    {
        using WorkbookFile file = new WorkbookFile(target: target);
        Assert.Throws<InvalidDataException>(() => XlsxImportReader.GetSheets(file.Path));
    }

    [Fact]
    public void RejectsUnsupportedWorkbookAndMalformedXml()
    {
        using WorkbookFile unsupported = new WorkbookFile(contentType: "application/vnd.ms-excel.sheet.macroEnabled.main+xml");
        Assert.Throws<InvalidDataException>(() => XlsxImportReader.GetSheets(unsupported.Path));
        using WorkbookFile malformed = new WorkbookFile(sheet: "<worksheet>");
        var sheet = XlsxImportReader.GetSheets(malformed.Path)[0];
        Assert.Throws<InvalidDataException>(() => XlsxImportReader.ReadRows(malformed.Path, sheet, CancellationToken.None).ToArray());
    }

    [Theory]
    [InlineData("<c r='A1' t='s'><v>2</v></c>")]
    [InlineData("<c r='XFE1'><v>1</v></c>")]
    [InlineData("<c r='A1' t='b'><v>yes</v></c>")]
    [InlineData("<c r='A1' t='unknown'><v>1</v></c>")]
    public void RejectsInvalidCells(string cell)
    {
        using WorkbookFile file = new WorkbookFile(sheet: $"<worksheet xmlns=\"{Main}\"><sheetData><row r=\"1\">{cell}</row></sheetData></worksheet>");
        var sheet = XlsxImportReader.GetSheets(file.Path)[0];
        Assert.Throws<InvalidDataException>(() => XlsxImportReader.ReadRows(file.Path, sheet, CancellationToken.None).ToArray());
    }

    [Fact]
    public void RejectsDtdAndNonZipInput()
    {
        using WorkbookFile file = new WorkbookFile(shared: $"<!DOCTYPE sst [<!ENTITY x 'bad'>]><sst xmlns=\"{Main}\"><si><t>&x;</t></si></sst>");
        var sheet = XlsxImportReader.GetSheets(file.Path)[0];
        Assert.Throws<InvalidDataException>(() => XlsxImportReader.ReadRows(file.Path, sheet, CancellationToken.None).ToArray());
        string path = System.IO.Path.Combine(Environment.CurrentDirectory, $"xlsx-test-{Guid.NewGuid():N}.xlsx");
        try
        {
            File.WriteAllText(path, "not a zip");
            var error = Assert.Throws<InvalidDataException>(() => XlsxImportReader.GetSheets(path));
            Assert.Contains("encrypted", error.Message);
        }
        finally { File.Delete(path); }
    }
}
