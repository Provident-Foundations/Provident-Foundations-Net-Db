using System.Globalization;
using System.IO.Compression;
using System.Xml;
using System.Xml.Linq;

namespace NetDb.Management.Studio.Importing;

/// <summary>A worksheet identity from a particular workbook; retain it unchanged when reading rows.</summary>
internal sealed record XlsxSheet(string Name, string RelationshipId, string PartPath);

/// <summary>
/// Reads stored cell text, not Excel's displayed text. In particular, dates and times stored as
/// numbers remain serial numbers; styles and number formats are not applied. The first returned
/// row can be used as a header. Only physically present rows are returned, with missing cells empty.
/// </summary>
internal static class XlsxImportReader
{
    private const long MaxPartBytes = 128L * 1024 * 1024;
    private const long MaxPackageBytes = 256L * 1024 * 1024;
    private const int MaxColumns = 16384;
    private const int MaxRows = 1048576;
    private const int MaxSharedStrings = 1000000;
    private static readonly XNamespace Main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private static readonly XNamespace OfficeRel = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private static readonly XNamespace PackageRel = "http://schemas.openxmlformats.org/package/2006/relationships";
    private static readonly XNamespace Content = "http://schemas.openxmlformats.org/package/2006/content-types";
    private const string RelBase = "http://schemas.openxmlformats.org/officeDocument/2006/relationships/";

    internal static IReadOnlyList<XlsxSheet> GetSheets(string path)
    {
        try
        {
            using ZipArchive package = Open(path);
            return Discover(package).Sheets;
        }
        catch (XmlException ex) { throw new InvalidDataException("Invalid XLSX XML.", ex); }
    }

    /// <summary>Streams physical rows, including the first row; empty cells are empty strings.</summary>
    internal static IEnumerable<string[]> ReadRows(string path, XlsxSheet sheet, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        return TranslateXmlErrors(ReadRowsCore(path, sheet, cancellationToken));
    }

    private static IEnumerable<string[]> TranslateXmlErrors(IEnumerable<string[]> source)
    {
        using IEnumerator<string[]> enumerator = source.GetEnumerator();
        while (true)
        {
            bool more;
            try
            {
                more = enumerator.MoveNext();
            }
            catch (XmlException ex) { throw new InvalidDataException("Invalid XLSX XML.", ex); }
            if (!more)
            {
                yield break;
            }

            yield return enumerator.Current;
        }
    }

    private static IEnumerable<string[]> ReadRowsCore(string path, XlsxSheet sheet, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        using ZipArchive package = Open(path);
        Workbook workbook = Discover(package);
        if (!workbook.Sheets.Contains(sheet))
        {
            throw new InvalidDataException("The selected worksheet does not belong to this workbook.");
        }

        List<string> strings = ReadSharedStrings(package, workbook.SharedStringsPath, token);
        using XmlReader xml = OpenXml(package, sheet.PartPath);
        xml.MoveToContent();
        if (xml.LocalName != "worksheet" || xml.NamespaceURI != Main.NamespaceName)
        {
            throw new InvalidDataException("Invalid or unsupported worksheet XML.");
        }

        int lastRow = 0;
        bool seenSheetData = false, inSheetData = false;
        while (xml.Read())
        {
            token.ThrowIfCancellationRequested();
            if (xml.NodeType == XmlNodeType.Element && xml.Depth == 1 && xml.LocalName == "sheetData" && xml.NamespaceURI == Main.NamespaceName)
            {
                if (seenSheetData)
                {
                    throw new InvalidDataException("Duplicate worksheet sheetData.");
                }

                seenSheetData = true;
                inSheetData = !xml.IsEmptyElement;
            }
            else if (xml.NodeType == XmlNodeType.EndElement && xml.Depth == 1 && xml.LocalName == "sheetData" && xml.NamespaceURI == Main.NamespaceName)
            {
                inSheetData = false;
            }
            else if (xml.NodeType == XmlNodeType.Element && xml.Depth == 2 && xml.LocalName == "row" && xml.NamespaceURI == Main.NamespaceName && inSheetData)
            {
                using XmlReader sub = xml.ReadSubtree();
                var row = XElement.Load(sub);
                int rowNumber = row.Attribute("r") is { } r ? ParsePositive(r.Value, MaxRows, "row") : lastRow + 1;
                if (rowNumber <= lastRow || rowNumber > MaxRows)
                {
                    throw new InvalidDataException("Invalid worksheet row order.");
                }

                lastRow = rowNumber;
                var values = new List<string>();
                foreach (XElement cell in row.Elements(Main + "c"))
                {
                    token.ThrowIfCancellationRequested();
                    int column = cell.Attribute("r") is { } reference ? ParseCellReference(reference.Value, rowNumber) : values.Count;
                    if (column < values.Count || column >= MaxColumns)
                    {
                        throw new InvalidDataException("Invalid worksheet cell order.");
                    }

                    while (values.Count < column)
                    {
                        values.Add(string.Empty);
                    }

                    values.Add(CellText(cell, strings));
                }
                yield return values.ToArray();
            }
        }
        if (!seenSheetData)
        {
            throw new InvalidDataException("Worksheet has no sheetData.");
        }
    }

    private static string CellText(XElement cell, IReadOnlyList<string> strings)
    {
        string type = (string?)cell.Attribute("t") ?? "n";
        string value = (string?)cell.Element(Main + "v") ?? string.Empty;
        if (type is "n" or "s" or "b" or "str" or "e" or "d" && cell.Element(Main + "v") is null && cell.Element(Main + "f") is not null)
        {
            return string.Empty;
        }

        switch (type)
        {
            case "s":
                if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int index) || index < 0 || index >= strings.Count)
                {
                    throw new InvalidDataException("Invalid shared string index.");
                }

                return strings[index];
            case "inlineStr":
                XElement? inline = cell.Element(Main + "is");
                if (inline is null)
                {
                    throw new InvalidDataException("Missing inline string.");
                }

                return RichText(inline);
            case "b":
                if (value != "0" && value != "1")
                {
                    throw new InvalidDataException("Invalid boolean cell.");
                }

                return value;
            case "n":
            case "str":
            case "e":
            case "d":
                return value;
            default:
                throw new InvalidDataException($"Unsupported cell type '{type}'.");
        }
    }

    private static string RichText(XElement parent) => string.Concat(parent.Elements().Where(e => e.Name == Main + "t" || e.Name == Main + "r").Select(e => e.Name == Main + "t" ? e.Value : string.Concat(e.Elements(Main + "t").Select(t => t.Value))));

    private static List<string> ReadSharedStrings(ZipArchive package, string? path, CancellationToken token)
    {
        var result = new List<string>();
        if (path is null)
        {
            return result;
        }

        using XmlReader xml = OpenXml(package, path);
        xml.MoveToContent();
        if (xml.LocalName != "sst" || xml.NamespaceURI != Main.NamespaceName)
        {
            throw new InvalidDataException("Invalid shared string table.");
        }

        while (xml.Read())
        {
            token.ThrowIfCancellationRequested();
            if (xml.NodeType == XmlNodeType.Element && xml.Depth == 1 && xml.LocalName == "si" && xml.NamespaceURI == Main.NamespaceName)
            {
                if (result.Count == MaxSharedStrings)
                {
                    throw new InvalidDataException("Too many shared strings.");
                }

                using XmlReader sub = xml.ReadSubtree();
                result.Add(RichText(XElement.Load(sub)));
            }
        }
        return result;
    }

    private sealed record Workbook(List<XlsxSheet> Sheets, string? SharedStringsPath);
    private sealed record Relationship(string Type, string Target);

    private static Workbook Discover(ZipArchive package)
    {
        Dictionary<string, Relationship> root = Relationships(package, "_rels/.rels", "");
        Relationship[] office = root.Values.Where(r => r.Type == RelBase + "officeDocument").ToArray();
        if (office.Length != 1)
        {
            throw new InvalidDataException("Missing or unsupported XLSX workbook relationship (encrypted files are unsupported).");
        }

        string workbookPath = office[0].Target;
        XDocument types = LoadXml(package, "[Content_Types].xml");
        if (types.Root?.Name != Content + "Types" || !types.Root.Elements(Content + "Override").Any(e => (string?)e.Attribute("PartName") == "/" + workbookPath && (string?)e.Attribute("ContentType") == "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"))
        {
            throw new InvalidDataException("Unsupported workbook type; only unencrypted .xlsx workbooks are supported.");
        }

        Dictionary<string, Relationship> relationships = Relationships(package, RelationshipPath(workbookPath), workbookPath);
        XDocument document = LoadXml(package, workbookPath);
        if (document.Root?.Name != Main + "workbook")
        {
            throw new InvalidDataException("Invalid or unsupported workbook XML.");
        }

        var sheets = new List<XlsxSheet>();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (XElement element in document.Root.Element(Main + "sheets")?.Elements(Main + "sheet") ?? Enumerable.Empty<XElement>())
        {
            string name = (string?)element.Attribute("name") ?? throw new InvalidDataException("Worksheet has no name.");
            string id = (string?)element.Attribute(OfficeRel + "id") ?? throw new InvalidDataException("Worksheet has no relationship.");
            if (name.Length == 0 || !ids.Add(id) || !relationships.TryGetValue(id, out Relationship? rel) || rel.Type != RelBase + "worksheet")
            {
                throw new InvalidDataException("Invalid or unsupported worksheet relationship.");
            }

            RequireEntry(package, rel.Target);
            sheets.Add(new XlsxSheet(name, id, rel.Target));
        }
        Relationship[] shared = relationships.Values.Where(r => r.Type == RelBase + "sharedStrings").ToArray();
        if (shared.Length > 1)
        {
            throw new InvalidDataException("Multiple shared string tables.");
        }

        return new Workbook(sheets, shared.SingleOrDefault()?.Target);
    }

    private static Dictionary<string, Relationship> Relationships(ZipArchive package, string part, string source)
    {
        XDocument doc = LoadXml(package, part);
        if (doc.Root?.Name != PackageRel + "Relationships")
        {
            throw new InvalidDataException("Invalid relationships XML.");
        }

        var result = new Dictionary<string, Relationship>(StringComparer.Ordinal);
        foreach (XElement item in doc.Root.Elements(PackageRel + "Relationship"))
        {
            string id = (string?)item.Attribute("Id") ?? throw new InvalidDataException("Relationship has no ID.");
            string type = (string?)item.Attribute("Type") ?? throw new InvalidDataException("Relationship has no type.");
            string target = (string?)item.Attribute("Target") ?? throw new InvalidDataException("Relationship has no target.");
            // External relationships are never dereferenced; relevant ones are rejected explicitly.
            if ((string?)item.Attribute("TargetMode") == "External")
            {
                if (type == RelBase + "worksheet" || type == RelBase + "sharedStrings" || type == RelBase + "officeDocument")
                {
                    throw new InvalidDataException("External workbook relationships are unsupported.");
                }

                continue;
            }
            if (!result.TryAdd(id, new Relationship(type, Resolve(source, target))))
            {
                throw new InvalidDataException("Duplicate relationship ID.");
            }
        }
        return result;
    }

    private static string RelationshipPath(string part)
    {
        int slash = part.LastIndexOf('/');
        return (slash < 0 ? "" : part[..(slash + 1)]) + "_rels/" + part[(slash + 1)..] + ".rels";
    }

    private static string Resolve(string source, string target)
    {
        if (target.Contains('\\') || target.Contains('?') || target.Contains('#') || target.Contains(':') || target.Contains('%'))
        {
            throw new InvalidDataException("Unsafe or unsupported package relationship target.");
        }

        int slash = source.LastIndexOf('/');
        string combined = target.StartsWith('/') ? target[1..] : (slash < 0 ? "" : source[..(slash + 1)]) + target;
        var parts = new List<string>();
        foreach (string segment in combined.Split('/'))
        {
            if (segment == "..")
            {
                if (parts.Count == 0)
                {
                    throw new InvalidDataException("Package relationship escapes the archive.");
                }

                parts.RemoveAt(parts.Count - 1);
            }
            else if (segment == ".")
            {
            }
            else if (segment.Length == 0)
            {
                throw new InvalidDataException("Invalid package relationship path.");
            }
            else
            {
                parts.Add(segment);
            }
        }
        if (parts.Count == 0)
        {
            throw new InvalidDataException("Invalid package relationship path.");
        }

        return string.Join('/', parts);
    }

    private static ZipArchive Open(string path)
    {
        ZipArchive archive;
        try
        {
            archive = ZipFile.OpenRead(path);
        }
        catch (InvalidDataException ex) { throw new InvalidDataException("Invalid or encrypted XLSX package; encrypted workbooks are unsupported.", ex); }
        try
        {
            long total = 0;
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (archive.Entries.Count > 10000)
            {
                throw new InvalidDataException("Too many ZIP entries.");
            }

            foreach (ZipArchiveEntry entry in archive.Entries)
            {
                if (!names.Add(entry.FullName) || entry.FullName.Contains('\\') || entry.FullName.StartsWith('/') || entry.FullName.Split('/').Any(s => s == "." || s == ".."))
                {
                    throw new InvalidDataException("Unsafe or duplicate ZIP entry.");
                }

                if (entry.Length > MaxPartBytes || (total += entry.Length) > MaxPackageBytes)
                {
                    throw new InvalidDataException("XLSX package exceeds resource limits.");
                }
            }
            return archive;
        }
        catch { archive.Dispose(); throw; }
    }

    private static ZipArchiveEntry RequireEntry(ZipArchive package, string path) => package.GetEntry(path) ?? throw new InvalidDataException($"Missing XLSX part: {path}.");
    private static XmlReader OpenXml(ZipArchive package, string path) => XmlReader.Create(RequireEntry(package, path).Open(), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = MaxPartBytes, CloseInput = true });
    private static XDocument LoadXml(ZipArchive package, string path)
    {
        using XmlReader reader = OpenXml(package, path);
        return XDocument.Load(reader);
    }
    private static int ParsePositive(string value, int max, string what) => int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int n) && n > 0 && n <= max ? n : throw new InvalidDataException($"Invalid {what} number.");
    private static int ParseCellReference(string reference, int row)
    {
        int i = 0, column = 0;
        while (i < reference.Length && reference[i] >= 'A' && reference[i] <= 'Z')
        {
            column = column * 26 + reference[i++] - 'A' + 1;
            if (column > MaxColumns)
            {
                throw new InvalidDataException("Invalid cell reference.");
            }
        }
        if (i == 0 || ParsePositive(reference[i..], MaxRows, "cell row") != row)
        {
            throw new InvalidDataException("Invalid cell reference.");
        }

        return column - 1;
    }
}
