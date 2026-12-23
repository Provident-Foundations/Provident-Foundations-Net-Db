using System.Collections;
using System.Data;
using System.Data.Common;

namespace Provident.Foundations.NetDb.Data;

/// <summary>
/// Reads, forward only, the rows a command returned: one result set for each SELECT, OUTPUT or
/// RETURNING in its script, in order.
/// </summary>
/// <remarks>
/// The result rows are materialized when the command runs, so reading holds no database lock and
/// other commands may run meanwhile. Reference-type values can still be shared with database rows;
/// callers must not mutate those values in place.
/// </remarks>
public sealed class NetDbDataReader : DbDataReader
{
    private readonly DataTableReader rows;
    private readonly int _recordsAffected;

    /// <summary>
    /// The connection to close with the reader, for <see cref="CommandBehavior.CloseConnection"/>; null otherwise.
    /// </summary>
    private NetDbConnection? _closeWith;

    /// <summary>
    /// Makes a reader over a command's results.
    /// </summary>
    /// <param name="results">The result sets, in order; none when the command returned no rows.</param>
    /// <param name="recordsAffected">The rows the command inserted, updated and deleted, or -1 when it only read.</param>
    /// <param name="closeWith">The connection to close with the reader, or null.</param>
    internal NetDbDataReader(IReadOnlyCollection<DataTable> results, int recordsAffected, NetDbConnection? closeWith)
    {
        rows = new DataTableReader(results.Count > 0 ? [.. results] : [new DataTable("Result")]);
        this._recordsAffected = recordsAffected;
        this._closeWith = closeWith;
    }

    /// <summary>
    /// Always 0: result sets do not nest.
    /// </summary>
    public override int Depth => 0;

    /// <inheritdoc/>
    public override int FieldCount => rows.FieldCount;

    /// <inheritdoc/>
    public override bool HasRows => rows.HasRows;

    /// <inheritdoc/>
    public override bool IsClosed => rows.IsClosed;

    /// <summary>
    /// The number of rows the command inserted, updated and deleted; -1 when its script only read.
    /// </summary>
    public override int RecordsAffected => _recordsAffected;

    /// <inheritdoc/>
    public override object this[int ordinal] => rows[ordinal];

    /// <inheritdoc/>
    public override object this[string name] => rows[name];

    /// <inheritdoc/>
    public override bool Read() => rows.Read();

    /// <inheritdoc/>
    public override bool NextResult() => rows.NextResult();

    /// <inheritdoc/>
    public override bool GetBoolean(int ordinal) => rows.GetBoolean(ordinal);

    /// <inheritdoc/>
    public bool? GetBooleanNullable(int ordinal) => rows.IsDBNull(ordinal) ? null : rows.GetBoolean(ordinal);

    /// <inheritdoc/>
    public override byte GetByte(int ordinal) => rows.GetByte(ordinal);

    /// <inheritdoc/>
    public override long GetBytes(int ordinal, long dataOffset, byte[]? buffer, int bufferOffset, int length) =>
        rows.GetBytes(ordinal, dataOffset, buffer, bufferOffset, length);

    /// <inheritdoc/>
    public override char GetChar(int ordinal) => rows.GetChar(ordinal);

    /// <inheritdoc/>
    public override long GetChars(int ordinal, long dataOffset, char[]? buffer, int bufferOffset, int length) =>
        rows.GetChars(ordinal, dataOffset, buffer, bufferOffset, length);

    /// <inheritdoc/>
    public override string GetDataTypeName(int ordinal) => rows.GetDataTypeName(ordinal);

    /// <inheritdoc/>
    public override DateTime GetDateTime(int ordinal) => rows.GetDateTime(ordinal);

    /// <summary>
    /// Gets the date and time value from the specified position, if present.
    /// </summary>
    /// <param name="ordinal">The zero-based column ordinal.</param>
    /// <returns>The date and time value, or <see langword="null"/> if the content is null.</returns>
    public DateTime? GetDateTimeNullable(int ordinal) => rows.IsDBNull(ordinal) ? null : rows.GetDateTime(ordinal);

    /// <inheritdoc/>
    public override decimal GetDecimal(int ordinal) => rows.GetDecimal(ordinal);

    /// <inheritdoc/>
    public override double GetDouble(int ordinal) => rows.GetDouble(ordinal);

    /// <inheritdoc/>
    public override Type GetFieldType(int ordinal) => rows.GetFieldType(ordinal);

    /// <inheritdoc/>
    public override float GetFloat(int ordinal) => rows.GetFloat(ordinal);

    /// <inheritdoc/>
    public override Guid GetGuid(int ordinal) => rows.GetGuid(ordinal);

    /// <inheritdoc/>
    public override short GetInt16(int ordinal) => rows.GetInt16(ordinal);

    /// <inheritdoc/>
    public override int GetInt32(int ordinal) => rows.GetInt32(ordinal);
    /// <summary>
    /// Gets the integer value from the specified position, if present.
    /// </summary>
    /// <param name="ordinal"></param>
    /// <returns>
    /// The integer value that was read, or <b>null</b> if the content is <b>null</b>.
    /// </returns>
    public int? GetInt32Nullable(int ordinal) => rows.IsDBNull(ordinal) ? null : rows.GetInt32(ordinal);

    /// <inheritdoc/>
    public override long GetInt64(int ordinal) => rows.GetInt64(ordinal);

    /// <inheritdoc/>
    public override string GetName(int ordinal) => rows.GetName(ordinal);

    /// <inheritdoc/>
    public override int GetOrdinal(string name) => rows.GetOrdinal(name);

    /// <inheritdoc/>
    public override string GetString(int ordinal) => rows.GetString(ordinal);
    /// <summary>
    /// Gets the string value from the specified position, if present.
    /// </summary>
    /// <param name="ordinal">The zero-based column ordinal.</param>
    /// <returns>The string value, or <see langword="null"/> if the content is null.</returns>
    public string? GetStringNullable(int ordinal) => rows.IsDBNull(ordinal) ? null : rows.GetString(ordinal);

    /// <inheritdoc/>
    public override object GetValue(int ordinal) => rows.GetValue(ordinal);

    /// <inheritdoc/>
    public override int GetValues(object[] values) => rows.GetValues(values);

    /// <inheritdoc/>
    public override bool IsDBNull(int ordinal) => rows.IsDBNull(ordinal);

    /// <inheritdoc/>
    public override DataTable? GetSchemaTable() => rows.GetSchemaTable();

    /// <inheritdoc/>
    public override IEnumerator GetEnumerator() => new DbEnumerator(this, closeReader: false);

    /// <summary>
    /// Closes the reader, and its connection when the command asked for that.
    /// </summary>
    public override void Close()
    {
        rows.Close();
        NetDbConnection? connection = _closeWith;
        _closeWith = null;
        connection?.Close();
    }
}
