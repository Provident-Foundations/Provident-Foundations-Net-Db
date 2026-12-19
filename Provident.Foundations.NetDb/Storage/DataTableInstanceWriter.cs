using System.Collections;
using System.Data;
using System.Diagnostics;
using System.Text;
using Provident.Foundations.Common;

namespace Provident.Foundations.NetDb.Storage;

/// <summary>
/// Writes <see cref="DataTable"/> schemas and rows to a stream in the Provident Foundations NetDb checkpoint format, and
/// change-log records of row changes, which <see cref="DataTableInstanceReader"/> reads back.
/// </summary>
/// <remarks>
/// Layout. Integers are little-endian; <c>string</c> is <see cref="BinaryWriter.Write(string)"/>'s
/// 7-bit length prefix followed by UTF-8.
/// <code>
/// file       := int32 magic ("FKDB"), int32 version (2), int64 sequence, int32 tableCount, table[tableCount],
///               int32 foreignKeyCount, foreignKey[foreignKeyCount]
/// table      := string name, bool caseSensitive, string namespace, string prefix,
///               int32 columnCount, column[columnCount], int32 uniqueCount, unique[uniqueCount],
///               int32 propertyCount, property[propertyCount], int32 rowCount, row[rowCount]
/// column     := bool allowDBNull, bool autoIncrement, int64 seed, int64 step, string caption,
///               string name, string namespace, string prefix, bool unique, int32 maxLength,
///               int32 typeCode, int32 ordinal, cell default
/// unique     := string name, bool isPrimaryKey, columns
/// property   := string key, int32 -1, string value | string key, int32 n, string[n] values
/// foreignKey := string name, int32 childTable, int32 parentTable, columns child, columns parent,
///               byte deleteRule, byte updateRule, byte acceptRejectRule
/// columns    := int32 count, int32 ordinal[count]
/// row        := cell[columnCount]
/// cell       := bool isNull, then unless null: int32 byteCount, byte[byteCount] value
/// changes    := int64 sequence, int32 changeCount, change[changeCount]
/// change     := byte 1 (insert), string table, cells current
///             | byte 2 (update), string table, cells original, cells current
///             | byte 3 (delete), string table, cells original
/// cells      := int32 columnCount, cell[columnCount]
/// </code>
/// The sequence of a file is that of the last change-log record its rows include; 0 when none.
/// Version 1 files lack the sequence, column defaults and properties, and still load.
/// Files containing TIME or DATE columns require a reader that recognizes their type codes.
/// Older DATE columns encoded as DateTime remain DateTime when loaded.
/// Only table <see cref="DataTable.ExtendedProperties"/> whose keys are strings and whose values are
/// strings or string arrays are saved, such as the plain indexes of <see cref="Provident.Foundations.NetDb.Schema.TableExtensions"/>.
/// Unique constraints, primary keys included, belong to their table. Foreign keys join two
/// tables, so they follow all the tables and name them by position in the file; the rules are
/// the <see cref="Rule"/> and <see cref="AcceptRejectRule"/> values.
/// Type codes are <see cref="TypeCode"/> values (3-18), plus <see cref="GuidTypeCode"/>,
/// <see cref="ByteArrayTypeCode"/>, <see cref="TimeTypeCode"/> and <see cref="DateOnlyTypeCode"/>. Values are encoded as:
/// <code>
/// Boolean                      1 byte, 0 or 1
/// SByte, Byte                  1 byte
/// Int16..UInt64, Single,
/// Double                       the value's own little-endian bytes
/// Char                         2 bytes: the UTF-16 code unit
/// Decimal                      16 bytes: lo, mid, hi, flags (decimal.GetBits order)
/// DateTime                     8 bytes: DateTime.ToBinary, which keeps Kind
/// String                       UTF-8, no terminator
/// Guid                         16 bytes: Guid.ToByteArray
/// byte[]                       the bytes as-is
/// Time                         4 bytes: whole seconds since midnight (0-86399)
/// DateOnly                     4 bytes: DateOnly.DayNumber (0-3652058)
/// </code>
/// Values are written to the stream using a buffer that is reused for string encoding.
/// </remarks>
public sealed class DataTableInstanceWriter : IDisposable
{
    /// <summary>
    /// Type code stored for <see cref="Guid"/> columns, which <see cref="TypeCode"/> lumps in with Object.
    /// </summary>
    internal const int GuidTypeCode = 100;

    /// <summary>
    /// Type code stored for <see cref="byte"/>[] columns, which <see cref="TypeCode"/> lumps in with Object.
    /// </summary>
    internal const int ByteArrayTypeCode = 101;

    /// <summary>
    /// Type code stored for <see cref="Time"/> columns.
    /// </summary>
    internal const int TimeTypeCode = 102;

    /// <summary>
    /// Type code stored for <see cref="DateOnly"/> columns.
    /// </summary>
    internal const int DateOnlyTypeCode = 103;

    /// <summary>
    /// First four bytes of every file: "FKDB" as a little-endian int32.
    /// </summary>
    internal const int Magic = 0x42444B46;

    /// <summary>
    /// File format version, which follows <see cref="Magic"/>; raise it whenever the layout changes.
    /// </summary>
    internal const int Version = 2;

    /// <summary>
    /// The kinds of change in a change-log record.
    /// </summary>
    internal const byte Insert = 1, Update = 2, Delete = 3;

    private readonly BinaryWriter _writer;
    private byte[] _buffer = new byte[256];

    /// <summary>
    /// Creates a writer over <paramref name="stream"/>.
    /// </summary>
    /// <param name="stream">The destination; written from its current position.</param>
    /// <param name="leaveOpen">True to leave <paramref name="stream"/> open when this writer is disposed.</param>
    public DataTableInstanceWriter(Stream stream, bool leaveOpen = false) =>
        _writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen);

    /// <summary>
    /// Writes a whole file: the header, every table, then the foreign keys between them, and flushes.
    /// </summary>
    /// <remarks>
    /// Before writing, validates column types, foreign key parent tables, and child row references.
    /// This does not prevent later serialization or I/O failures. The foreign key check matters
    /// because tables outside a <see cref="DataSet"/> can accept keys without enforcing them, while
    /// <see cref="DataTableInstanceReader.ReadAll"/> enforces them.
    /// </remarks>
    /// <param name="tables">The tables, in the order <see cref="DataTableInstanceReader.ReadAll"/> will return them.</param>
    /// <param name="sequence">The sequence of the last change-log record the rows include; 0 for none.</param>
    /// <exception cref="ArgumentException">
    /// A table appears more than once.
    /// </exception>
    /// <exception cref="NotSupportedException">
    /// A column's type has no encoding.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// A foreign key refers to a table not in <paramref name="tables"/>, or a child row has no parent row.
    /// </exception>
    public void WriteAll(DataTableCollection tables, long sequence = 0)
    {
        Dictionary<DataTable, int> position = new Dictionary<DataTable, int>(tables.Count);
        for (int t = 0; t < tables.Count; t++)
        {
            if (!position.TryAdd(tables[t], t))
            {
                throw new ArgumentException($"Table '{tables[t].TableName}' appears more than once.", nameof(tables));
            }

            foreach (DataColumn column in tables[t].Columns)
            {
                CodeFromType(column.DataType);
            }
        }

        List<ForeignKeyConstraint> foreignKeys = new List<ForeignKeyConstraint>();
        foreach (DataTable table in tables)
        {
            foreach (Constraint constraint in table.Constraints)
            {
                if (constraint is ForeignKeyConstraint foreignKey)
                {
                    if (!position.ContainsKey(foreignKey.RelatedTable))
                    {
                        throw new InvalidOperationException(
                            $"Foreign key '{foreignKey.ConstraintName}' on table '{table.TableName}' refers to table " +
                            $"'{foreignKey.RelatedTable.TableName}', which is not being saved.");
                    }

                    CheckParentRows(foreignKey);
                    foreignKeys.Add(foreignKey);
                }
            }
        }

        _writer.Write(Magic);
        _writer.Write(Version);
        _writer.Write(sequence);
        _writer.Write(tables.Count);
        foreach (DataTable table in tables)
        {
            Write(table);
        }

        _writer.Write(foreignKeys.Count);
        foreach (ForeignKeyConstraint foreignKey in foreignKeys)
        {
            _writer.Write(foreignKey.ConstraintName);
            _writer.Write(position[foreignKey.Table!]);
            _writer.Write(position[foreignKey.RelatedTable]);
            WriteColumns(foreignKey.Columns);
            WriteColumns(foreignKey.RelatedColumns);
            _writer.Write((byte)foreignKey.DeleteRule);
            _writer.Write((byte)foreignKey.UpdateRule);
            _writer.Write((byte)foreignKey.AcceptRejectRule);
        }
        _writer.Flush();
    }

    /// <summary>
    /// Writes one table's schema, unique constraints (primary key included), string properties and current rows.
    /// </summary>
    /// <remarks>
    /// Foreign keys are not written here: they join tables, so <see cref="WriteAll"/> writes them.
    /// Deleted rows are skipped; other rows are written as their current values.
    /// Every column type is checked before anything is written, so an unsupported
    /// column leaves the stream untouched.
    /// </remarks>
    /// <param name="table">The table.</param>
    /// <exception cref="NotSupportedException">
    /// A column's type has no encoding.
    /// </exception>
    public void Write(DataTable table)
    {
        DataColumnCollection columns = table.Columns;
        int[] codes = new int[columns.Count];
        for (int c = 0; c < codes.Length; c++)
        {
            codes[c] = CodeFromType(columns[c].DataType);
        }

        _writer.Write(table.TableName);
        _writer.Write(table.CaseSensitive);
        _writer.Write(table.Namespace);
        _writer.Write(table.Prefix);
        _writer.Write(codes.Length);
        for (int c = 0; c < codes.Length; c++)
        {
            DataColumn column = columns[c];
            _writer.Write(column.AllowDBNull);
            _writer.Write(column.AutoIncrement);
            _writer.Write(column.AutoIncrementSeed);
            _writer.Write(column.AutoIncrementStep);
            _writer.Write(column.Caption);
            _writer.Write(column.ColumnName);
            _writer.Write(column.Namespace);
            _writer.Write(column.Prefix);
            _writer.Write(column.Unique);
            _writer.Write(column.MaxLength);
            _writer.Write(codes[c]);
            _writer.Write(c);
            WriteCell(codes[c], column.DefaultValue);
        }

        int uniqueCount = 0;
        foreach (Constraint constraint in table.Constraints)
        {
            if (constraint is UniqueConstraint)
            {
                uniqueCount++;
            }
        }

        _writer.Write(uniqueCount);
        foreach (Constraint constraint in table.Constraints)
        {
            if (constraint is UniqueConstraint unique)
            {
                _writer.Write(unique.ConstraintName);
                _writer.Write(unique.IsPrimaryKey);
                WriteColumns(unique.Columns);
            }
        }

        List<DictionaryEntry> properties = table.ExtendedProperties.Cast<DictionaryEntry>().Where(p => p is { Key: string, Value: string or string[] }).ToList();
        _writer.Write(properties.Count);
        foreach (DictionaryEntry property in properties)
        {
            _writer.Write((string)property.Key);
            if (property.Value is string text)
            {
                _writer.Write(-1);
                _writer.Write(text);
                continue;
            }
            var values = (string[])property.Value!;
            _writer.Write(values.Length);
            foreach (string value in values)
            {
                _writer.Write(value);
            }
        }

        int rowCount = 0;
        foreach (DataRow row in table.Rows)
        {
            if (row.RowState != DataRowState.Deleted)
            {
                rowCount++;
            }
        }

        _writer.Write(rowCount);

        foreach (DataRow row in table.Rows)
        {
            if (row.RowState == DataRowState.Deleted)
            {
                continue;
            }

            for (int c = 0; c < codes.Length; c++)
            {
                WriteCell(codes[c], row[c]);
            }
        }
    }

    /// <summary>
    /// Writes one change-log record's payload: the row changes of one committed write.
    /// </summary>
    /// <remarks>
    /// A row is described by its values, so the record applies to the tables as the last
    /// checkpoint saved them, whatever the rows' order: an added row by its current values, a
    /// deleted one by its original values, and a modified one by both.
    /// </remarks>
    /// <param name="sequence">The record's number, one more than the last record's.</param>
    /// <param name="rows">The rows, each <see cref="DataRowState.Added"/>, <see cref="DataRowState.Modified"/> or <see cref="DataRowState.Deleted"/>.</param>
    /// <exception cref="ArgumentException">
    /// A row is in another state.
    /// </exception>
    /// <exception cref="NotSupportedException">
    /// A column's type has no encoding.
    /// </exception>
    public void WriteChanges(long sequence, IReadOnlyCollection<DataRow> rows)
    {
        _writer.Write(sequence);
        _writer.Write(rows.Count);
        foreach (DataRow row in rows)
        {
            byte kind = row.RowState switch
            {
                DataRowState.Added => Insert,
                DataRowState.Modified => Update,
                DataRowState.Deleted => Delete,
                var state => throw new ArgumentException($"A {state} row is not a change.", nameof(rows)),
            };
            _writer.Write(kind);
            _writer.Write(row.Table.TableName);
            if (kind != Insert)
            {
                WriteCells(row, DataRowVersion.Original);
            }

            if (kind != Delete)
            {
                WriteCells(row, DataRowVersion.Current);
            }
        }
        _writer.Flush();
    }

    /// <summary>
    /// Flushes and releases the underlying writer, and the stream unless it was left open.
    /// </summary>
    public void Dispose() => _writer.Dispose();

    /// <summary>
    /// Writes one version of a row's values as a count and cells.
    /// </summary>
    /// <param name="row">The row.</param>
    /// <param name="version">The version: the original values or the current ones.</param>
    private void WriteCells(DataRow row, DataRowVersion version)
    {
        DataColumnCollection columns = row.Table.Columns;
        _writer.Write(columns.Count);
        for (int c = 0; c < columns.Count; c++)
        {
            WriteCell(CodeFromType(columns[c].DataType), row[c, version]);
        }
    }

    /// <summary>
    /// Writes one cell: whether it is null, then its value unless it is.
    /// </summary>
    /// <param name="code">The column's type code.</param>
    /// <param name="value">The value, of the column's type, or <see cref="DBNull"/>.</param>
    private void WriteCell(int code, object value)
    {
        bool isNull = value is DBNull;
        _writer.Write(isNull);
        if (!isNull)
        {
            WriteValue(code, value);
        }
    }

    /// <summary>
    /// Writes a constraint's columns as a count and their ordinals.
    /// </summary>
    /// <param name="columns">The columns, in key order.</param>
    private void WriteColumns(DataColumn[] columns)
    {
        _writer.Write(columns.Length);
        foreach (DataColumn column in columns)
        {
            _writer.Write(column.Ordinal);
        }
    }

    /// <summary>
    /// Checks that every child row of a foreign key has a parent row, as .NET would on load.
    /// </summary>
    /// <remarks>
    /// Follows <see cref="ForeignKeyConstraint"/>'s own rule: only a child row whose key columns are
    /// all null needs no parent; a partly null key must still match a parent row. Parents are looked up through a sorted <see cref="DataView"/>, which compares
    /// keys with the parent table's own case and culture settings, so the check costs O(n log n).
    /// </remarks>
    /// <param name="foreignKey">The foreign key.</param>
    /// <exception cref="InvalidOperationException">
    /// A child row has no parent row.
    /// </exception>
    private static void CheckParentRows(ForeignKeyConstraint foreignKey)
    {
        DataColumn[] childColumns = foreignKey.Columns;
        string sort = string.Join(",", foreignKey.RelatedColumns.Select(column =>
            "[" + column.ColumnName.Replace(@"\", @"\\").Replace("]", @"\]") + "]"));
        using DataView parents = new DataView(foreignKey.RelatedTable, null, sort, DataViewRowState.CurrentRows);
        object[] key = new object[childColumns.Length];
        DataTable child = foreignKey.Table!;
        for (int r = 0; r < child.Rows.Count; r++)
        {
            DataRow row = child.Rows[r];
            if (row.RowState == DataRowState.Deleted)
            {
                continue;
            }

            bool allNull = true;
            for (int k = 0; k < key.Length; k++)
            {
                allNull &= (key[k] = row[childColumns[k]]) is DBNull;
            }

            if (!allNull && parents.Find(key) < 0)
            {
                throw new InvalidOperationException(
                    $"Row {r} of table '{child.TableName}' has no parent in table '{foreignKey.RelatedTable.TableName}' " +
                    $"for foreign key '{foreignKey.ConstraintName}' (key {string.Join(", ", key.Select(v => v is DBNull ? "NULL" : v))}); the file could not be loaded.");
            }
        }
    }

    /// <summary>
    /// Gives the code stored in the file for a column's data type.
    /// </summary>
    /// <param name="type">The column's <see cref="DataColumn.DataType"/>.</param>
    /// <returns>
    /// The code that <see cref="DataTableInstanceReader"/> turns back into <paramref name="type"/>.
    /// </returns>
    /// <exception cref="NotSupportedException">
    /// The type cannot be stored; this includes enums, whose <see cref="TypeCode"/> is their underlying integer's.
    /// </exception>
    internal static int CodeFromType(Type type) =>
        type == typeof(Guid) ? GuidTypeCode
        : type == typeof(byte[]) ? ByteArrayTypeCode
        : type == typeof(Time) ? TimeTypeCode
        : type == typeof(DateOnly) ? DateOnlyTypeCode
        : !type.IsEnum && Type.GetTypeCode(type) is not (TypeCode.Empty or TypeCode.Object or TypeCode.DBNull)
            ? (int)Type.GetTypeCode(type)
            : throw new NotSupportedException($"Column type {type} cannot be stored.");

    /// <summary>
    /// Writes one non-null value as its byte count followed by its encoding.
    /// </summary>
    /// <param name="code">The column's type code, from <see cref="CodeFromType"/>.</param>
    /// <param name="value">The value, already of the column's type.</param>
    private void WriteValue(int code, object value)
    {
        switch (code)
        {
            case (int)TypeCode.Boolean:
                _writer.Write(1);
                _writer.Write((bool)value);
                break;
            case (int)TypeCode.SByte:
                _writer.Write(1);
                _writer.Write((sbyte)value);
                break;
            case (int)TypeCode.Byte:
                _writer.Write(1);
                _writer.Write((byte)value);
                break;
            case (int)TypeCode.Int16:
                _writer.Write(2);
                _writer.Write((short)value);
                break;
            case (int)TypeCode.UInt16:
                _writer.Write(2);
                _writer.Write((ushort)value);
                break;
            // BinaryWriter.Write(char) would write UTF-8, whose length varies; store the code unit.
            case (int)TypeCode.Char:
                _writer.Write(2);
                _writer.Write((ushort)(char)value);
                break;
            case (int)TypeCode.Int32:
                _writer.Write(4);
                _writer.Write((int)value);
                break;
            case (int)TypeCode.UInt32:
                _writer.Write(4);
                _writer.Write((uint)value);
                break;
            case (int)TypeCode.Int64:
                _writer.Write(8);
                _writer.Write((long)value);
                break;
            case (int)TypeCode.UInt64:
                _writer.Write(8);
                _writer.Write((ulong)value);
                break;
            case (int)TypeCode.Single:
                _writer.Write(4);
                _writer.Write((float)value);
                break;
            case (int)TypeCode.Double:
                _writer.Write(8);
                _writer.Write((double)value);
                break;
            case (int)TypeCode.Decimal:
                _writer.Write(16);
                _writer.Write((decimal)value);
                break;
            case (int)TypeCode.DateTime:
                _writer.Write(8);
                _writer.Write(((DateTime)value).ToBinary());
                break;
            case TimeTypeCode:
                _writer.Write(4);
                _writer.Write(((Time)value).TotalSeconds);
                break;
            case DateOnlyTypeCode:
                _writer.Write(4);
                _writer.Write(((DateOnly)value).DayNumber);
                break;
            case (int)TypeCode.String:
                string text = (string)value;
                int max = Encoding.UTF8.GetMaxByteCount(text.Length);
                if (_buffer.Length < max)
                {
                    _buffer = new byte[System.Math.Max(max, _buffer.Length * 2)];
                }

                int length = Encoding.UTF8.GetBytes(text, _buffer);
                _writer.Write(length);
                _writer.Write(_buffer, 0, length);
                break;
            case GuidTypeCode:
                Span<byte> guid = stackalloc byte[16];
                ((Guid)value).TryWriteBytes(guid);
                _writer.Write(16);
                _writer.Write(guid);
                break;
            case ByteArrayTypeCode:
                byte[] bytes = (byte[])value;
                _writer.Write(bytes.Length);
                _writer.Write(bytes);
                break;
            default:
                throw new UnreachableException($"Type code {code} passed CodeFromType but has no encoding.");
        }
    }
}
