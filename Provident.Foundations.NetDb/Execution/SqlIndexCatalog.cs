using System.Data;
using System.Runtime.CompilerServices;
using Provident.Foundations.NetDb.Evaluation;
using Provident.Foundations.NetDb.Schema;

namespace Provident.Foundations.NetDb.Execution;

/// <summary>
/// Builds and caches equality lookups for columns covered by a declared index or key.
/// </summary>
internal static class SqlIndexCatalog
{
    private static readonly ConditionalWeakTable<DataTable, TableIndexes> Tables = new();

    public static bool TryGetEqualityRows(DataTable table, DataColumn column, object? value, out IReadOnlyList<DataRow> rows,
        CancellationToken cancellationToken = default)
    {
        rows = [];
        if (!IsIndexed(table, column))
        {
            return false;
        }

        if (value is null)
        {
            return true;
        }

        if (value.GetType() != column.DataType && !(SqlValues.IsNumber(value) && IsNumericType(column.DataType)))
        {
            return false;
        }

        rows = Tables.GetValue(table, static _ => new TableIndexes()).Find(column, value, table, cancellationToken);
        return true;
    }

    public static void Invalidate(DataTable table)
    {
        if (Tables.TryGetValue(table, out TableIndexes? indexes))
        {
            indexes.Invalidate();
        }
    }

    private static bool IsNumericType(Type type) => Type.GetTypeCode(type) is
        TypeCode.SByte or TypeCode.Byte or TypeCode.Int16 or TypeCode.UInt16 or TypeCode.Int32 or TypeCode.UInt32
        or TypeCode.Int64 or TypeCode.UInt64 or TypeCode.Single or TypeCode.Double or TypeCode.Decimal;

    private static bool IsIndexed(DataTable table, DataColumn column)
    {
        if (table.PrimaryKey.FirstOrDefault() == column)
        {
            return true;
        }

        if (table.Constraints.OfType<UniqueConstraint>().Any(key => key.Columns.FirstOrDefault() == column))
        {
            return true;
        }

        return table.PlainIndexes().Any(index => index.Columns.Length > 0
            && index.Columns[0].Equals(column.ColumnName, StringComparison.OrdinalIgnoreCase));
    }

    private sealed class TableIndexes
    {
        private readonly object _gate = new();
        private readonly Dictionary<DataColumn, Dictionary<object, DataRow[]>> _indexes = new();

        public IReadOnlyList<DataRow> Find(DataColumn column, object value, DataTable table, CancellationToken cancellationToken)
        {
            lock (_gate)
            {
                if (!_indexes.TryGetValue(column, out Dictionary<object, DataRow[]>? index))
                {
                    Dictionary<object, List<DataRow>> building = new Dictionary<object, List<DataRow>>(SqlValues.ValueComparer);
                    foreach (DataRow row in table.LiveRows())
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        if (row[column] is DBNull)
                        {
                            continue;
                        }

                        object key = row[column];
                        if (!building.TryGetValue(key, out List<DataRow>? candidateRows))
                        {
                            candidateRows = [];
                            building.Add(key, candidateRows);
                        }
                        candidateRows.Add(row);
                    }

                    index = building.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray(), SqlValues.ValueComparer);
                    _indexes.Add(column, index);
                }

                cancellationToken.ThrowIfCancellationRequested();
                return index.TryGetValue(value, out DataRow[]? matches) ? matches : [];
            }
        }

        public void Invalidate()
        {
            lock (_gate)
            {
                _indexes.Clear();
            }
        }
    }
}
