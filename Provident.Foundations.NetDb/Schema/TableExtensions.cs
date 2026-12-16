using System.Data;
using System.Globalization;

namespace Provident.Foundations.NetDb.Schema;

/// <summary>
/// Looks up a table's columns, constraints, plain indexes and live rows by the rules SQL names
/// follow: without regard to case.
/// </summary>
internal static class TableExtensions
{
    /// <summary>
    /// The <see cref="DataTable.ExtendedProperties"/> key prefix of a plain index.
    /// </summary>
    public const string IndexKey = "Provident.Foundations.NetDb.Index:";

    /// <summary>
    /// The <see cref="DataTable.ExtendedProperties"/> key of a table's description; a column's
    /// description is this plus <c>:</c> and the column's name.
    /// </summary>
    public const string DescriptionKey = "Provident.Foundations.NetDb.Description";

    /// <summary>
    /// Gets the <see cref="DataTable.ExtendedProperties"/> key that holds a description.
    /// </summary>
    /// <param name="column">The column's name; null for the table's description.</param>
    /// <returns>
    /// The key.
    /// </returns>
    public static string DescriptionKeyFor(string? column) => column is null ? DescriptionKey : DescriptionKey + ":" + column;

    /// <summary>
    /// Finds a column by name, ignoring case.
    /// </summary>
    /// <param name="table">The table.</param>
    /// <param name="name">The name.</param>
    /// <returns>
    /// The column, or null.
    /// </returns>
    public static DataColumn? FindColumn(this DataTable table, string name)
    {
        foreach (DataColumn c in table.Columns)
        {
            if (c.ColumnName.Equals(name, StringComparison.OrdinalIgnoreCase))
            {
                return c;
            }
        }

        return null;
    }

    /// <summary>
    /// Gets a column by name, ignoring case.
    /// </summary>
    /// <param name="table">The table.</param>
    /// <param name="name">The name.</param>
    /// <returns>
    /// The column.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// There is no such column.
    /// </exception>
    public static DataColumn ColumnNamed(this DataTable table, string name) =>
        table.FindColumn(name) ?? throw new InvalidOperationException($"Column '{name}' does not exist in table '{table.TableName}'.");

    /// <summary>
    /// Gets the columns of a key or index.
    /// </summary>
    /// <param name="table">The table.</param>
    /// <param name="names">The column names.</param>
    /// <returns>
    /// The columns, in the order named.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// No names are given, one is repeated, or a column does not exist.
    /// </exception>
    public static DataColumn[] ColumnsNamed(this DataTable table, IReadOnlyCollection<string> names)
    {
        if (names.Count == 0)
        {
            throw new InvalidOperationException("A key or index needs at least one column.");
        }

        DataColumn[] columns = names.Select(table.ColumnNamed).ToArray();
        if (columns.Distinct().Count() != columns.Length)
        {
            throw new InvalidOperationException($"Columns ({columns.Names()}) name a column twice.");
        }

        return columns;
    }

    /// <summary>
    /// Finds a constraint by name, ignoring case.
    /// </summary>
    /// <param name="table">The table that holds it.</param>
    /// <param name="name">The name.</param>
    /// <returns>
    /// The constraint, or null.
    /// </returns>
    public static Constraint? FindConstraint(this DataTable table, string name)
    {
        foreach (Constraint c in table.Constraints)
        {
            if (c.ConstraintName.Equals(name, StringComparison.OrdinalIgnoreCase))
            {
                return c;
            }
        }

        return null;
    }

    /// <summary>
    /// Lists a table's plain indexes.
    /// </summary>
    /// <param name="table">The table.</param>
    /// <returns>
    /// Each index's <see cref="DataTable.ExtendedProperties"/> key, name and column names.
    /// </returns>
    public static IEnumerable<(string Key, string Name, string[] Columns)> PlainIndexes(this DataTable table)
    {
        foreach (object key in table.ExtendedProperties.Keys)
        {
            if (key is string k && k.StartsWith(IndexKey, StringComparison.Ordinal) && table.ExtendedProperties[k] is string[] columns)
            {
                yield return (k, k[IndexKey.Length..], columns);
            }
        }
    }

    /// <summary>
    /// Tells whether a table has an index (plain, or a unique key other than the primary key) of a given name.
    /// </summary>
    /// <param name="table">The table.</param>
    /// <param name="name">The index's name.</param>
    /// <returns>
    /// True when it has.
    /// </returns>
    public static bool HasIndex(this DataTable table, string name) =>
        table.PlainIndexes().Any(i => i.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
        || table.FindConstraint(name) is UniqueConstraint { IsPrimaryKey: false };

    /// <summary>
    /// Chooses the name of a new key or index, which must not clash with another in its table.
    /// </summary>
    /// <param name="table">The table that will hold it.</param>
    /// <param name="name">The name given; null to make one from <paramref name="generated"/>.</param>
    /// <param name="generated">The name to use when none is given; a number is added if it is taken.</param>
    /// <returns>
    /// The name.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// <paramref name="name"/> is given and taken.
    /// </exception>
    public static string NewKeyName(this DataTable table, string? name, string generated)
    {
        bool Taken(string n) => table.FindConstraint(n) is not null
                                || table.PlainIndexes().Any(i => i.Name.Equals(n, StringComparison.OrdinalIgnoreCase));
        if (name is not null)
        {
            return Taken(name) ? throw new InvalidOperationException($"Table '{table.TableName}' already has a key or index named '{name}'.") : name;
        }

        string candidate = generated;
        for (int n = 1; Taken(candidate); n++)
        {
            candidate = generated + n.ToString(CultureInfo.InvariantCulture);
        }

        return candidate;
    }

    /// <summary>
    /// Lists a table's rows that are not deleted.
    /// </summary>
    /// <param name="table">The table.</param>
    /// <returns>
    /// The rows whose current values can be read.
    /// </returns>
    public static IEnumerable<DataRow> LiveRows(this DataTable table) =>
        table.Rows.Cast<DataRow>().Where(row => row.RowState != DataRowState.Deleted);
}
