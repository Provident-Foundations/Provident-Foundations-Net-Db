using System.Data;
using System.Text;

namespace Provident.Foundations.NetDb.Storage;

/// <summary>
/// Reads <see cref="DataTable"/> schemas and rows written by <see cref="DataTableInstanceWriter"/>.
/// </summary>
/// <remarks>
/// The file layout and value encodings are documented on <see cref="DataTableInstanceWriter"/>.
/// Fixed-size values are read straight from the stream into the row; strings decode from one
/// reused buffer. Rows load inside <see cref="DataTable.BeginLoadData"/>, so indexes and
/// constraints are rebuilt once per table rather than once per row, and arrive in the
/// <see cref="DataRowState.Unchanged"/> state, as data fresh from storage should.
/// Damaged input raises <see cref="InvalidDataException"/> or <see cref="EndOfStreamException"/>
/// rather than producing wrong values.
/// Constraints are restored after a table's rows, so each is validated once, not per row.
/// </remarks>
public sealed class DataTableInstanceReader : IDisposable
{
    private readonly BinaryReader _reader;
    private byte[] _buffer = new byte[256];
    private int _version = DataTableInstanceWriter.Version;

    /// <summary>
    /// Creates a reader over <paramref name="stream"/>.
    /// </summary>
    /// <param name="stream">The source; read from its current position.</param>
    /// <param name="leaveOpen">True to leave <paramref name="stream"/> open when this reader is disposed.</param>
    public DataTableInstanceReader(Stream stream, bool leaveOpen = false) =>
        _reader = new BinaryReader(stream, Encoding.UTF8, leaveOpen);

    /// <summary>
    /// The sequence of the last change-log record that the file read by <see cref="ReadAll"/> includes; 0 when none.
    /// </summary>
    public long Sequence { get; private set; }

    /// <summary>
    /// Reads a whole file written by <see cref="DataTableInstanceWriter.WriteAll"/>, or by version 1.
    /// </summary>
    /// <remarks>
    /// The tables are placed in one new <see cref="DataSet"/>, because .NET enforces foreign keys
    /// only between tables that share a <see cref="DataSet"/>.
    /// </remarks>
    /// <returns>
    /// The tables, in the order they were written, with their foreign keys in force.
    /// </returns>
    /// <exception cref="InvalidDataException">
    /// The data is not a Provident Foundations NetDb file, is another format version, or is damaged.
    /// </exception>
    public List<DataTable> ReadAll()
    {
        if (_reader.ReadInt32() != DataTableInstanceWriter.Magic)
        {
            throw new InvalidDataException("Not a Provident Foundations NetDb file.");
        }

        _version = _reader.ReadInt32();
        if (_version is < 1 or > DataTableInstanceWriter.Version)
        {
            throw new InvalidDataException(
                $"Provident Foundations NetDb format version {_version} is not supported; this build reads versions 1 to {DataTableInstanceWriter.Version}.");
        }

        Sequence = _version >= 2 ? _reader.ReadInt64() : 0;

        int count = ReadCount("table");
        List<DataTable> tables = new List<DataTable>();
        DataSet set = new DataSet();
        for (int t = 0; t < count; t++)
        {
            DataTable table = Read();
            if (set.Tables.Contains(table.TableName, table.Namespace))
            {
                throw new InvalidDataException($"Table '{table.TableName}' appears more than once.");
            }

            set.Tables.Add(table);
            tables.Add(table);
        }

        int foreignKeyCount = ReadCount("foreign key");
        for (int f = 0; f < foreignKeyCount; f++)
        {
            string name = _reader.ReadString();
            DataTable child = tables[ReadTableIndex(tables.Count)];
            DataTable parent = tables[ReadTableIndex(tables.Count)];
            DataColumn[] childColumns = ReadColumns(child);
            DataColumn[] parentColumns = ReadColumns(parent);
            Rule deleteRule = ReadEnum<Rule>();
            Rule updateRule = ReadEnum<Rule>();
            AcceptRejectRule acceptRejectRule = ReadEnum<AcceptRejectRule>();
            Restore(child, name, () => new ForeignKeyConstraint(name, parentColumns, childColumns)
            {
                DeleteRule = deleteRule,
                UpdateRule = updateRule,
                AcceptRejectRule = acceptRejectRule,
            });
        }
        return tables;
    }

    /// <summary>
    /// Reads one table written by <see cref="DataTableInstanceWriter.Write"/>.
    /// </summary>
    /// <returns>
    /// The table, with its schema, unique constraints (primary key included), string properties and rows.
    /// </returns>
    public DataTable Read()
    {
        DataTable table = new DataTable(_reader.ReadString());
        table.CaseSensitive = _reader.ReadBoolean();
        table.Namespace = _reader.ReadString();
        table.Prefix = _reader.ReadString();

        int columnCount = ReadCount("column");
        List<int> codes = new List<int>();
        for (int c = 0; c < columnCount; c++)
        {
            bool allowDBNull = _reader.ReadBoolean();
            bool autoIncrement = _reader.ReadBoolean();
            long seed = _reader.ReadInt64();
            long step = _reader.ReadInt64();
            string caption = _reader.ReadString();
            string name = _reader.ReadString();
            string ns = _reader.ReadString();
            string prefix = _reader.ReadString();
            _reader.ReadBoolean(); // Unique: applied by the unique constraints below, which also keep its name.
            int maxLength = _reader.ReadInt32();
            int code = _reader.ReadInt32();
            int ordinal = _reader.ReadInt32();
            if (ordinal != c)
            {
                throw new InvalidDataException($"Column '{name}' has ordinal {ordinal}; expected {c}.");
            }

            object defaultValue = _version >= 2 && !_reader.ReadBoolean() ? ReadValue(code) : DBNull.Value;

            // DataType is set first, by the constructor, so AutoIncrement never coerces it.
            table.Columns.Add(new DataColumn(name, TypeFromCode(code))
            {
                DefaultValue = defaultValue,
                AllowDBNull = allowDBNull,
                AutoIncrementSeed = seed,
                AutoIncrementStep = step,
                AutoIncrement = autoIncrement,
                Caption = caption,
                Namespace = ns,
                Prefix = prefix,
                MaxLength = maxLength,
            });
            codes.Add(code);
        }

        int uniqueCount = ReadCount("unique constraint");
        List<(string Name, bool IsPrimaryKey, DataColumn[] Columns)> uniques = new List<(string Name, bool IsPrimaryKey, DataColumn[] Columns)>();
        for (int u = 0; u < uniqueCount; u++)
        {
            uniques.Add((_reader.ReadString(), _reader.ReadBoolean(), ReadColumns(table)));
        }

        int propertyCount = _version >= 2 ? ReadCount("property") : 0;
        for (int p = 0; p < propertyCount; p++)
        {
            string key = _reader.ReadString();
            int count = _reader.ReadInt32();
            if (count < -1)
            {
                throw new InvalidDataException($"Property '{key}' of table '{table.TableName}' has {count} values.");
            }

            table.ExtendedProperties[key] = count == -1 ? _reader.ReadString() : Enumerable.Range(0, count).Select(_ => _reader.ReadString()).ToArray();
        }

        int rowCount = ReadCount("row");
        table.MinimumCapacity = System.Math.Min(rowCount, 1 << 16);
        object[] values = new object[columnCount];
        table.BeginLoadData();
        for (int r = 0; r < rowCount; r++)
        {
            for (int c = 0; c < columnCount; c++)
            {
                values[c] = _reader.ReadBoolean() ? DBNull.Value : ReadValue(codes[c]);
            }

            table.LoadDataRow(values, fAcceptChanges: true);
        }
        table.EndLoadData();

        foreach ((string name, bool isPrimaryKey, DataColumn[] columns) in uniques)
        {
            Restore(table, name, () => new UniqueConstraint(name, columns, isPrimaryKey));
        }

        return table;
    }

    /// <summary>
    /// Reads one change-log record's payload, written by <see cref="DataTableInstanceWriter.WriteChanges"/>,
    /// and applies it to <paramref name="set"/>.
    /// </summary>
    /// <remarks>
    /// Every row the record names is found, by its original values, before any changes, so a
    /// record applies to the tables as they stood when it was written. Then deletions and updates
    /// are made, then insertions, and the changed rows are accepted. Of identical rows, any will
    /// do; a primary key, when there is one, finds the row at once, and otherwise rows are searched.
    /// Constraints should be off (<see cref="DataSet.EnforceConstraints"/>) while records are
    /// applied, since the steps of a write need not each keep them.
    /// </remarks>
    /// <param name="set">The tables, as the previous record left them.</param>
    /// <returns>
    /// The record's sequence.
    /// </returns>
    /// <exception cref="InvalidDataException">
    /// The record is damaged, names a table that does not exist, or a row that cannot be found.
    /// </exception>
    public long ApplyChanges(DataSet set)
    {
        long sequence = _reader.ReadInt64();
        int count = ReadCount("change");
        List<(byte Kind, DataTable Table, object[]? Original, object[]? Current)> changes = new List<(byte Kind, DataTable Table, object[]? Original, object[]? Current)>(count);
        for (int k = 0; k < count; k++)
        {
            byte kind = _reader.ReadByte();
            if (kind is not (DataTableInstanceWriter.Insert or DataTableInstanceWriter.Update or DataTableInstanceWriter.Delete))
            {
                throw new InvalidDataException($"Change kind {kind} is not valid.");
            }

            string name = _reader.ReadString();
            DataTable table = set.Tables[name] ?? throw new InvalidDataException($"A change names table '{name}', which does not exist.");
            object[]? original = kind == DataTableInstanceWriter.Insert ? null : ReadCells(table);
            object[]? current = kind == DataTableInstanceWriter.Delete ? null : ReadCells(table);
            changes.Add((kind, table, original, current));
        }

        HashSet<DataRow> claimed = new HashSet<DataRow>();
        List<DataRow?> targets = changes.Select(change => change.Original is null ? null : Locate(change.Table, change.Original, claimed)).ToList();
        List<DataRow> touched = new List<DataRow>(count);
        for (int k = 0; k < count; k++)
        {
            // A cascading foreign key may already have deleted or changed the row; deleting it again is skipped.
            DataRow? row = targets[k];
            if (row is null || row.RowState is DataRowState.Deleted or DataRowState.Detached)
            {
                continue;
            }

            if (changes[k].Kind == DataTableInstanceWriter.Delete)
            {
                row.Delete();
            }
            else
            {
                row.ItemArray = changes[k].Current!;
            }

            touched.Add(row);
        }
        foreach ((byte kind, DataTable table, _, object[]? current) in changes)
        {
            if (kind == DataTableInstanceWriter.Insert)
            {
                touched.Add(table.Rows.Add(current!));
            }
        }

        foreach (DataRow row in touched)
        {
            if (row.RowState != DataRowState.Detached)
            {
                row.AcceptChanges();
            }
        }

        return sequence;
    }

    /// <summary>
    /// Releases the underlying reader, and the stream unless it was left open.
    /// </summary>
    public void Dispose() => _reader.Dispose();

    /// <summary>
    /// Reads one non-null value: its byte count, then its encoding.
    /// </summary>
    /// <remarks>
    /// Matching on (code, byte count) together rejects a fixed-size value of the wrong size.
    /// </remarks>
    /// <param name="code">The column's type code.</param>
    /// <returns>
    /// The value, boxed as the column's type.
    /// </returns>
    /// <exception cref="InvalidDataException">
    /// The byte count is wrong for the type, or a Boolean byte is not 0 or 1.
    /// </exception>
    private object ReadValue(int code) => (code, _reader.ReadInt32()) switch
    {
        ((int)TypeCode.Boolean, 1) => _reader.ReadByte() switch
        {
            0 => false,
            1 => true,
            var b => throw new InvalidDataException($"Boolean byte is {b}; expected 0 or 1."),
        },
        ((int)TypeCode.SByte, 1) => _reader.ReadSByte(),
        ((int)TypeCode.Byte, 1) => _reader.ReadByte(),
        ((int)TypeCode.Int16, 2) => _reader.ReadInt16(),
        ((int)TypeCode.UInt16, 2) => _reader.ReadUInt16(),
        ((int)TypeCode.Char, 2) => (char)_reader.ReadUInt16(),
        ((int)TypeCode.Int32, 4) => _reader.ReadInt32(),
        ((int)TypeCode.UInt32, 4) => _reader.ReadUInt32(),
        ((int)TypeCode.Int64, 8) => _reader.ReadInt64(),
        ((int)TypeCode.UInt64, 8) => _reader.ReadUInt64(),
        ((int)TypeCode.Single, 4) => _reader.ReadSingle(),
        ((int)TypeCode.Double, 8) => _reader.ReadDouble(),
        ((int)TypeCode.Decimal, 16) => _reader.ReadDecimal(),
        ((int)TypeCode.DateTime, 8) => DateTime.FromBinary(_reader.ReadInt64()),
        ((int)TypeCode.String, var n) => Encoding.UTF8.GetString(Fill(n)),
        (DataTableInstanceWriter.GuidTypeCode, 16) => new Guid(Fill(16)),
        (DataTableInstanceWriter.ByteArrayTypeCode, var n) => Fill(n).ToArray(),
        (DataTableInstanceWriter.TimeTypeCode, 4) => ReadTime(),
        (DataTableInstanceWriter.DateOnlyTypeCode, 4) => ReadDateOnly(),
        (var c, var n) => throw new InvalidDataException($"A {TypeFromCode(c).Name} value cannot be {n} bytes."),
    };

    private Provident.Foundations.Common.Time ReadTime()
    {
        int seconds = _reader.ReadInt32();
        if (seconds is < 0 or > 86399)
        {
            throw new InvalidDataException($"Time seconds {seconds} are outside the range 0 to 86399.");
        }

        return new Provident.Foundations.Common.Time(seconds);
    }

    private DateOnly ReadDateOnly()
    {
        int dayNumber = _reader.ReadInt32();
        if (dayNumber < DateOnly.MinValue.DayNumber || dayNumber > DateOnly.MaxValue.DayNumber)
        {
            throw new InvalidDataException($"Date day number {dayNumber} is outside the supported range.");
        }

        return DateOnly.FromDayNumber(dayNumber);
    }

    /// <summary>
    /// Reads a row's values written by <see cref="DataTableInstanceWriter.WriteChanges"/>.
    /// </summary>
    /// <param name="table">The row's table, whose columns give the types.</param>
    /// <returns>
    /// The values, <see cref="DBNull"/> for null.
    /// </returns>
    /// <exception cref="InvalidDataException">
    /// The number of values is not the table's number of columns, or a value is damaged.
    /// </exception>
    private object[] ReadCells(DataTable table)
    {
        int count = _reader.ReadInt32();
        if (count != table.Columns.Count)
        {
            throw new InvalidDataException($"A change to table '{table.TableName}' has {count} values for {table.Columns.Count} columns.");
        }

        var values = new object[count];
        for (int c = 0; c < count; c++)
        {
            values[c] = _reader.ReadBoolean() ? DBNull.Value : ReadValue(DataTableInstanceWriter.CodeFromType(table.Columns[c].DataType));
        }

        return values;
    }

    /// <summary>
    /// Finds a live row, not yet claimed, that holds exactly <paramref name="values"/>, and claims it.
    /// </summary>
    /// <param name="table">The table.</param>
    /// <param name="values">The row's values.</param>
    /// <param name="claimed">The rows the record has already found.</param>
    /// <returns>
    /// The row.
    /// </returns>
    /// <exception cref="InvalidDataException">
    /// There is no such row: the log does not belong with the file.
    /// </exception>
    private static DataRow Locate(DataTable table, object[] values, HashSet<DataRow> claimed)
    {
        DataColumn[] key = table.PrimaryKey;
        IEnumerable<DataRow> candidates = key.Length > 0
            ? table.Rows.Find(key.Select(column => values[column.Ordinal]).ToArray()) is { } byKey ? [byKey] : []
            : table.Rows.Cast<DataRow>();
        foreach (DataRow row in candidates)
        {
            if (row.RowState is not (DataRowState.Deleted or DataRowState.Detached) && !claimed.Contains(row) && Holds(row, values))
            {
                claimed.Add(row);
                return row;
            }
        }

        throw new InvalidDataException($"A change names a row of table '{table.TableName}' that does not exist; the log does not match the file.");
    }

    /// <summary>
    /// Tells whether a row holds exactly the given values.
    /// </summary>
    /// <param name="row">The row.</param>
    /// <param name="values">The values, by ordinal.</param>
    /// <returns>
    /// True when every value is equal; byte arrays compare by content.
    /// </returns>
    private static bool Holds(DataRow row, object[] values)
    {
        for (int c = 0; c < values.Length; c++)
        {
            if (!(row[c] is byte[] a && values[c] is byte[] b ? a.AsSpan().SequenceEqual(b) : row[c].Equals(values[c])))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Reads exactly <paramref name="count"/> bytes into the reused buffer.
    /// </summary>
    /// <param name="count">The byte count read from the file.</param>
    /// <returns>
    /// A view of the buffer, valid until the next call.
    /// </returns>
    /// <exception cref="EndOfStreamException">
    /// The stream ends first, or a seekable stream is shorter than <paramref name="count"/>;
    /// the latter is checked before allocating, so a damaged count cannot exhaust memory.
    /// </exception>
    private ReadOnlySpan<byte> Fill(int count)
    {
        Stream stream = _reader.BaseStream;
        if (count < 0 || (stream.CanSeek && count > stream.Length - stream.Position))
        {
            throw new EndOfStreamException($"A {count}-byte value runs past the end of the data.");
        }

        if (_buffer.Length < count)
        {
            _buffer = new byte[System.Math.Max(count, _buffer.Length * 2)];
        }

        for (int got = 0; got < count;)
        {
            int n = _reader.Read(_buffer, got, count - got);
            if (n == 0)
            {
                throw new EndOfStreamException($"Data ends inside a {count}-byte value.");
            }

            got += n;
        }
        return _buffer.AsSpan(0, count);
    }

    /// <summary>
    /// Creates a constraint and adds it to <paramref name="table"/>, which validates the rows already there.
    /// </summary>
    /// <param name="table">The table that owns the constraint (for a foreign key, the child).</param>
    /// <param name="name">The constraint's name, for the error message.</param>
    /// <param name="create">Creates the constraint.</param>
    /// <exception cref="InvalidDataException">
    /// The constraint is malformed or the rows break it.
    /// </exception>
    private static void Restore(DataTable table, string name, Func<Constraint> create)
    {
        try
        {
            table.Constraints.Add(create());
        }
        catch (Exception e) when (e is DataException or ArgumentException)
        {
            throw new InvalidDataException($"Constraint '{name}' on table '{table.TableName}' cannot be restored: {e.Message}", e);
        }
    }

    /// <summary>
    /// Reads a constraint's columns: a count, then that many ordinals.
    /// </summary>
    /// <param name="table">The table the ordinals index.</param>
    /// <returns>
    /// The columns, in key order.
    /// </returns>
    /// <exception cref="InvalidDataException">
    /// The count is zero or more than the table's columns, or an ordinal is out of range.
    /// </exception>
    private DataColumn[] ReadColumns(DataTable table)
    {
        int count = _reader.ReadInt32();
        if (count <= 0 || count > table.Columns.Count)
        {
            throw new InvalidDataException($"A key on table '{table.TableName}' has {count} columns.");
        }

        DataColumn[] columns = new DataColumn[count];
        for (int k = 0; k < count; k++)
        {
            int ordinal = _reader.ReadInt32();
            columns[k] = (uint)ordinal < (uint)table.Columns.Count
                ? table.Columns[ordinal]
                : throw new InvalidDataException($"A key on table '{table.TableName}' names column {ordinal}.");
        }
        return columns;
    }

    /// <summary>
    /// Reads a foreign key's table position.
    /// </summary>
    /// <param name="count">The number of tables in the file.</param>
    /// <returns>
    /// The position, checked to be in range.
    /// </returns>
    /// <exception cref="InvalidDataException">
    /// The position is out of range.
    /// </exception>
    private int ReadTableIndex(int count)
    {
        int index = _reader.ReadInt32();
        return (uint)index < (uint)count
            ? index
            : throw new InvalidDataException($"A foreign key names table {index}, but the file has {count}.");
    }

    /// <summary>
    /// Reads an enum stored as one byte, rejecting values the enum does not define.
    /// </summary>
    /// <typeparam name="T">
    /// The enum type.
    /// </typeparam>
    /// <returns>
    /// The value.
    /// </returns>
    /// <exception cref="InvalidDataException">
    /// The byte is not a defined value of <typeparamref name="T"/>.
    /// </exception>
    private T ReadEnum<T>() where T : struct, Enum
    {
        T value = (T)Enum.ToObject(typeof(T), _reader.ReadByte());
        return Enum.IsDefined(value) ? value : throw new InvalidDataException($"{value} is not a valid {typeof(T).Name}.");
    }

    /// <summary>
    /// Reads a table, column or row count.
    /// </summary>
    /// <param name="what">What is being counted, for the error message.</param>
    /// <returns>
    /// The count.
    /// </returns>
    /// <exception cref="InvalidDataException">
    /// The count is negative.
    /// </exception>
    private int ReadCount(string what)
    {
        int count = _reader.ReadInt32();
        return count >= 0 ? count : throw new InvalidDataException($"The {what} count is {count}.");
    }

    /// <summary>
    /// Turns a stored type code back into the column's data type.
    /// </summary>
    /// <param name="code">The stored code.</param>
    /// <returns>
    /// The column's <see cref="DataColumn.DataType"/>.
    /// </returns>
    /// <exception cref="InvalidDataException">
    /// The code names no storable type.
    /// </exception>
    private static Type TypeFromCode(int code) => code switch
    {
        (int)TypeCode.Boolean => typeof(bool),
        (int)TypeCode.Char => typeof(char),
        (int)TypeCode.SByte => typeof(sbyte),
        (int)TypeCode.Byte => typeof(byte),
        (int)TypeCode.Int16 => typeof(short),
        (int)TypeCode.UInt16 => typeof(ushort),
        (int)TypeCode.Int32 => typeof(int),
        (int)TypeCode.UInt32 => typeof(uint),
        (int)TypeCode.Int64 => typeof(long),
        (int)TypeCode.UInt64 => typeof(ulong),
        (int)TypeCode.Single => typeof(float),
        (int)TypeCode.Double => typeof(double),
        (int)TypeCode.Decimal => typeof(decimal),
        (int)TypeCode.DateTime => typeof(DateTime),
        (int)TypeCode.String => typeof(string),
        DataTableInstanceWriter.GuidTypeCode => typeof(Guid),
        DataTableInstanceWriter.ByteArrayTypeCode => typeof(byte[]),
        DataTableInstanceWriter.TimeTypeCode => typeof(Provident.Foundations.Common.Time),
        DataTableInstanceWriter.DateOnlyTypeCode => typeof(DateOnly),
        _ => throw new InvalidDataException($"Unknown column type code {code}."),
    };
}
