using System.Data;
using System.Text;
using NetDb.Management.Studio.TableData;
using NetDb.Management.Studio.TableDesigner;
using Provident.Foundations.NetDb;

namespace NetDb.Management.Studio.Importing;

// Source indexes are zero-based. Unmapped destination columns use their database default or NULL.
internal sealed record ImportMapping(int SourceIndex, string DestinationColumn);
internal sealed record ImportColumn(string Name, string SqlType, bool AllowNull = true, int MaxLength = -1);
internal sealed record ImportPreview(IReadOnlyList<string> Headers, IReadOnlyList<string[]> Rows);

/// <summary>Reads delimited files and imports them in a single database write.</summary>
internal static class DelimitedImportService
{
    public static ImportPreview Preview(string path, bool hasHeaders, CancellationToken cancellationToken = default)
    {
        using var source = new DelimitedSource(path, hasHeaders, cancellationToken);
        var rows = new List<string[]>();
        while (rows.Count < 5 && source.ReadRow() is { } row)
        {
            rows.Add(row);
        }

        return new ImportPreview(source.Headers, rows);
    }

    // The returned sequence owns the file until its enumerator is disposed.
    public static IEnumerable<string[]> ReadRows(string path, bool hasHeaders, CancellationToken cancellationToken = default)
    {
        using var source = new DelimitedSource(path, hasHeaders, cancellationToken);
        while (source.ReadRow() is { } row)
        {
            yield return row;
        }
    }

    public static Task<int> CreateAsync(Database database, string path, bool hasHeaders, string tableName,
        IReadOnlyList<ImportColumn> columns, IReadOnlyList<ImportMapping> mappings, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(database);
        ArgumentException.ThrowIfNullOrWhiteSpace(tableName);
        ArgumentNullException.ThrowIfNull(columns);
        ArgumentNullException.ThrowIfNull(mappings);
        // Snapshot caller-owned lists before the worker starts.
        ImportColumn[] definitions = columns.ToArray();
        ImportMapping[] selected = mappings.ToArray();
        string create = BuildCreate(tableName, definitions);
        return database.WriteAsync(token =>
        {
            using var source = new DelimitedSource(path, hasHeaders, token);
            database.Execute(create);
            return Insert(database, tableName, source.Headers, Enumerate(source), selected, hasHeaders ? 1 : 0, token);
        }, cancellationToken);
    }

    public static Task<int> AppendAsync(Database database, string path, bool hasHeaders, string tableName,
        IReadOnlyList<ImportMapping> mappings, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(database);
        ArgumentException.ThrowIfNullOrWhiteSpace(tableName);
        ArgumentNullException.ThrowIfNull(mappings);
        ImportMapping[] selected = mappings.ToArray();
        return database.WriteAsync(token =>
        {
            using var source = new DelimitedSource(path, hasHeaders, token);
            return Insert(database, tableName, source.Headers, Enumerate(source), selected, hasHeaders ? 1 : 0, token);
        }, cancellationToken);
    }

    // The provider is invoked and enumerated on the database worker, inside the atomic write.
    public static Task<int> CreateAsync(Database database, IReadOnlyList<string> headers,
        Func<CancellationToken, IEnumerable<string[]>> rows, string tableName,
        IReadOnlyList<ImportColumn> columns, IReadOnlyList<ImportMapping> mappings, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(database);
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(columns);
        ArgumentNullException.ThrowIfNull(mappings);
        ArgumentException.ThrowIfNullOrWhiteSpace(tableName);
        string[] names = ValidateHeaders(headers);
        string create = BuildCreate(tableName, columns.ToArray());
        ImportMapping[] selected = mappings.ToArray();
        return database.WriteAsync(token =>
        {
            database.Execute(create);
            return Insert(database, tableName, names, rows(token), selected, 0, token);
        }, cancellationToken);
    }

    public static Task<int> AppendAsync(Database database, IReadOnlyList<string> headers,
        Func<CancellationToken, IEnumerable<string[]>> rows, string tableName,
        IReadOnlyList<ImportMapping> mappings, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(database);
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(mappings);
        ArgumentException.ThrowIfNullOrWhiteSpace(tableName);
        string[] names = ValidateHeaders(headers);
        ImportMapping[] selected = mappings.ToArray();
        return database.WriteAsync(token => Insert(database, tableName, names, rows(token), selected, 0, token), cancellationToken);
    }

    private static string[] ValidateHeaders(IReadOnlyList<string> headers)
    {
        ArgumentNullException.ThrowIfNull(headers);
        string[] names = headers.ToArray();
        var unique = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (names.Length == 0 || names.Any(h => string.IsNullOrWhiteSpace(h) || !unique.Add(h)))
        {
            throw new ArgumentException("Source names must be nonempty and unique (ignoring case).", nameof(headers));
        }

        return names;
    }

    private static IEnumerable<string[]> Enumerate(DelimitedSource source)
    {
        while (source.ReadRow() is { } row)
        {
            yield return row;
        }
    }

    private static string BuildCreate(string tableName, ImportColumn[] columns)
    {
        if (columns.Length == 0)
        {
            throw new ArgumentException("At least one destination column is required.", nameof(columns));
        }

        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var definitions = new List<string>();
        foreach (ImportColumn column in columns)
        {
            if (column is null || string.IsNullOrWhiteSpace(column.Name) || !names.Add(column.Name))
            {
                throw new ArgumentException("Destination column names must be nonempty and unique.", nameof(columns));
            }

            SqlTypeInfo type = TypeCatalog.All.FirstOrDefault(t => string.Equals(t.SqlName, column.SqlType, StringComparison.OrdinalIgnoreCase))
                ?? throw new ArgumentException($"Unsupported SQL type '{column.SqlType}'.", nameof(columns));
            if (column.MaxLength != -1 && (!type.HasLength || column.MaxLength <= 0))
            {
                throw new ArgumentException($"Invalid length for '{column.Name}'.", nameof(columns));
            }

            string length = column.MaxLength > 0 ? $"({column.MaxLength})" : string.Empty;
            definitions.Add($"{SqlText.Quote(column.Name)} {type.SqlName}{length} {(column.AllowNull ? "NULL" : "NOT NULL")}");
        }
        return $"CREATE TABLE {SqlText.Quote(tableName)} ({string.Join(", ", definitions)})";
    }

    private static int Insert(Database database, string tableName, IReadOnlyList<string> headers, IEnumerable<string[]> rows,
        ImportMapping[] mappings, int recordOffset, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(rows);
        DataTable table = database.Table(tableName);
        if (mappings.Length == 0)
        {
            throw new ArgumentException("At least one mapping is required.", nameof(mappings));
        }

        var destinations = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var sources = new HashSet<int>();
        var mapped = new List<(ImportMapping Mapping, DataColumn Column)>();
        foreach (ImportMapping mapping in mappings)
        {
            if (mapping is null || mapping.SourceIndex < 0 || mapping.SourceIndex >= headers.Count || !sources.Add(mapping.SourceIndex))
            {
                throw new ArgumentException("Source indexes must be valid and unique.", nameof(mappings));
            }

            DataColumn? column = table.Columns.Cast<DataColumn>().FirstOrDefault(c => string.Equals(c.ColumnName, mapping.DestinationColumn, StringComparison.OrdinalIgnoreCase));
            if (column is null || !destinations.Add(column.ColumnName))
            {
                throw new ArgumentException($"Destination column '{mapping.DestinationColumn}' is missing or mapped more than once.", nameof(mappings));
            }

            if (column.AutoIncrement || column.ReadOnly || !CellValueText.IsSupported(column.DataType))
            {
                throw new ArgumentException($"Destination column '{column.ColumnName}' cannot be imported.", nameof(mappings));
            }

            mapped.Add((mapping, column));
        }
        foreach (DataColumn column in table.Columns)
        {
            if (!destinations.Contains(column.ColumnName) && !column.AutoIncrement && !column.ReadOnly && !column.AllowDBNull && column.DefaultValue is null or DBNull)
            {
                throw new ArgumentException($"Required column '{column.ColumnName}' has no mapping or default.", nameof(mappings));
            }
        }

        string sql = $"INSERT INTO {SqlText.Quote(table.TableName)} ({SqlText.Names(mapped.Select(m => m.Column.ColumnName))}) VALUES ({string.Join(", ", mapped.Select((_, i) => "@v" + i))})";
        int count = 0;
        foreach (string[] row in rows)
        {
            token.ThrowIfCancellationRequested();
            long recordNumber = (long)count + recordOffset + 1;
            if (row is null || row.Length != headers.Count || row.Any(value => value is null))
            {
                throw new FormatException($"Record {recordNumber} must contain exactly {headers.Count} non-null fields.");
            }

            var parameters = new Dictionary<string, object?>();
            for (int i = 0; i < mapped.Count; i++)
            {
                (ImportMapping mapping, DataColumn column) = mapped[i];
                string text = row[mapping.SourceIndex];
                object? value = null;
                string? error = null;
                // An imported NULL (any case) is a database NULL for every column type.
                bool isNull = text.Trim().Equals("NULL", StringComparison.OrdinalIgnoreCase);
                if (!isNull && !CellValueText.TryParse(column.DataType, text, out value, out error))
                {
                    throw new FormatException($"Record {recordNumber}, column '{headers[mapping.SourceIndex]}': {error}");
                }

                if (value is null && !column.AllowDBNull)
                {
                    if (column.DefaultValue is not null)
                    {
                        value = column.DefaultValue;
                    }
                    else
                    {
                        throw new FormatException($"Record {recordNumber}, column '{headers[mapping.SourceIndex]}' cannot be NULL.");
                    }
                }
                if (value is string s && column.MaxLength >= 0 && s.Length > column.MaxLength)
                {
                    throw new FormatException($"Record {recordNumber}, column '{headers[mapping.SourceIndex]}' exceeds the maximum length {column.MaxLength}.");
                }

                parameters.Add("v" + i, value);
            }
            database.Execute(sql, parameters);
            count = checked(count + 1);
        }
        return count;
    }
}

/// <summary>Strict, forward-only CSV/TSV reader. Record numbers include the header when present.</summary>
internal sealed class DelimitedSource : IDisposable
{
    private readonly StreamReader reader;
    private readonly char delimiter;
    private readonly CancellationToken cancellationToken;
    private string[]? pending;
    private bool finished;
    private int charsRead;
    public IReadOnlyList<string> Headers
    {
        get;
    }
    public long RecordNumber
    {
        get; private set;
    }

    public DelimitedSource(string path, bool hasHeaders, CancellationToken cancellationToken, char? selectedDelimiter = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        char automaticDelimiter = Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".csv" or ".txt" => ',',
            ".tsv" => '\t',
            _ => throw new NotSupportedException("Only .csv, .tsv, and .txt files are supported."),
        };
        delimiter = selectedDelimiter ?? automaticDelimiter;
        if (delimiter is not (',' or '\t' or ';'))
        {
            throw new ArgumentException("The delimiter must be a comma, tab, or semicolon.", nameof(selectedDelimiter));
        }

        this.cancellationToken = cancellationToken;
        cancellationToken.ThrowIfCancellationRequested();
        reader = new StreamReader(path, new UTF8Encoding(false, true), detectEncodingFromByteOrderMarks: true);
        try
        {
            string[] first = ParseRecord() ?? throw new FormatException("The file is empty.");
            RecordNumber = 1;
            if (hasHeaders)
            {
                ValidateHeaders(first);
                Headers = first;
            }
            else
            {
                Headers = Enumerable.Range(1, first.Length).Select(i => "Column" + i).ToArray();
                pending = first;
                RecordNumber = 0;
            }
        }
        catch
        {
            reader.Dispose();
            throw;
        }
    }

    /// <summary>Requires every field to have a nonempty header name, unique ignoring case.</summary>
    internal static void ValidateHeaders(IReadOnlyList<string> headers)
    {
        if (headers.Count == 0)
        {
            throw new FormatException("The file has no field headers. Add a header row or clear the 'first row contains headers' option.");
        }

        var seen = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < headers.Count; i++)
        {
            string name = headers[i];
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new FormatException($"Field header {i + 1} is missing. Every column needs a header name; add the name or clear the 'first row contains headers' option.");
            }

            if (!seen.TryAdd(name, i))
            {
                throw new FormatException($"Field header '{name}' in column {i + 1} duplicates column {seen[name] + 1} (names are compared ignoring case).");
            }
        }
    }

    public string[]? ReadRow()
    {
        cancellationToken.ThrowIfCancellationRequested();
        string[]? row = pending;
        pending = null;
        row ??= ParseRecord();
        if (row is null)
        {
            return null;
        }

        RecordNumber++;
        if (row.Length != Headers.Count)
        {
            throw new FormatException($"Record {RecordNumber} has {row.Length} fields; expected {Headers.Count}.");
        }

        return row;
    }

    private string[]? ParseRecord()
    {
        if (finished)
        {
            return null;
        }

        var fields = new List<string>();
        var field = new StringBuilder();
        bool quoted = false, afterQuote = false, atStart = true, any = false;
        while (true)
        {
            if ((charsRead++ & 4095) == 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
            }

            int next = reader.Read();
            if (next < 0)
            {
                finished = true;
                if (quoted)
                {
                    throw new FormatException($"Unclosed quoted field in record {RecordNumber + 1}.");
                }

                if (!any)
                {
                    return null;
                }

                fields.Add(field.ToString());
                return fields.ToArray();
            }
            any = true;
            char ch = (char)next;
            if (quoted)
            {
                if (ch == '"')
                {
                    if (reader.Peek() == '"')
                    {
                        reader.Read();
                        field.Append('"');
                    }
                    else
                    {
                        quoted = false;
                        afterQuote = true;
                    }
                }
                else
                {
                    field.Append(ch);
                }

                continue;
            }
            if (ch == delimiter)
            {
                fields.Add(field.ToString());
                field.Clear();
                atStart = true;
                afterQuote = false;
            }
            else if (ch == '\r' || ch == '\n')
            {
                if (ch == '\r' && reader.Peek() == '\n')
                {
                    reader.Read();
                }

                fields.Add(field.ToString());
                return fields.ToArray();
            }
            else if (ch == '"' && atStart && !afterQuote)
            {
                quoted = true;
                atStart = false;
            }
            else
            {
                if (ch == '"' || afterQuote)
                {
                    throw new FormatException($"Invalid quote in record {RecordNumber + 1}.");
                }

                field.Append(ch);
                atStart = false;
            }
        }
    }

    public void Dispose() => reader.Dispose();
}
