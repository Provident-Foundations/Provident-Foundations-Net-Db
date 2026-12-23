using Provident.Foundations.Abstractions;
using System.Data;

namespace Provident.Foundations.NetDb.Schema;

/// <summary>
/// Represents and manages the database and its tables, and lookups that span them.
/// </summary>
/// <remarks>
/// All tables share one <see cref="DataSet"/>, because .NET enforces foreign keys only between
/// tables in the same <see cref="DataSet"/>. The catalog takes no locks; its callers hold one.
/// </remarks>
/// <param name="set">The tables.</param>
internal sealed class Catalog(DataSet set) : DisposableObjectBase
{
    /// <summary>
    /// The set that holds the tables.
    /// </summary>
    private DataSet? _dataSet = set;

    /// <summary>
    /// The reference to the data set's list of tables.
    /// </summary>
    private IEnumerable<DataTable>? _tables;
    /// <summary>
    /// Cleans up the catalog and its tables.
    /// </summary>
    /// <param name="disposing">
    /// <b>true</b> to release both managed and unmanaged resources; <b>false</b> to release only unmanaged resources.
    /// </param>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _dataSet?.Clear();
        }

        _tables = null;
        _dataSet = null;
        base.Dispose(disposing);
    }
    /// <summary>
    /// Gets the reference to the underlying data set instance.
    /// </summary>
    /// <value>
    /// The <see cref="DataSet"/> instance on which the catalog is based.
    /// </value>
    /// <exception cref="ObjectDisposedException">The catalog has been disposed.</exception>
    public DataSet Set => _dataSet ?? throw new ObjectDisposedException(nameof(Catalog));

    /// <summary>
    /// Replaces the loaded dataset after another process has committed changes.
    /// </summary>
    public void Replace(DataSet replacement)
    {
        ObjectDisposedException.ThrowIf(_dataSet is null, this);
        _dataSet = replacement;
        _tables = null;
    }

    /// <summary>
    /// Gets the tables in the order they were added.
    /// </summary>
    /// <value>
    /// An enumerable of <see cref="DataTable"/> instances.
    /// </value>
    /// <exception cref="ObjectDisposedException">The catalog has been disposed.</exception>
    public IEnumerable<DataTable> Tables
    {
        get
        {
            if (_tables is not null)
            {
                return _tables;
            }

            ObjectDisposedException.ThrowIf(_dataSet is null, this);
            _tables = _dataSet.Tables.Cast<DataTable>();
            return _tables;
        }
    }

    /// <summary>
    /// Gets the reference to the table by name, ignoring case.
    /// </summary>
    /// <param name="name">
    /// A string containing the name to search for.
    /// </param>
    /// <returns>
    /// The <see cref="DataTable"/> with the specified name.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// No table has the specified name.
    /// </exception>
    public DataTable Get(string name)
    {
        return Find(name) ?? throw new InvalidOperationException($"Table '{name}' does not exist.");
    }

    /// <summary>
    /// Finds a table by name, ignoring case.
    /// </summary>
    /// <param name="name">The table name to find.</param>
    /// <returns>
    /// The matching <see cref="DataTable" />, or <b>null</b> if no table has the specified name.
    /// </returns>
    public DataTable? Find(string name)
    {
        DataTable? tableReference = null;

        ObjectDisposedException.ThrowIf(_dataSet is null, this);
        foreach (DataTable table in _dataSet.Tables)
        {
            if (table.TableName.Equals(name, StringComparison.OrdinalIgnoreCase))
            {
                tableReference = table;
            }
        }

        return tableReference;
    }

    /// <summary>
    /// Returns a list of every foreign key in the database.
    /// </summary>
    /// <returns>
    /// An <see cref="IEnumerable{T}"/> of <see cref="ForeignKeyConstraint"/> instances, each held by its child table.
    /// </returns>
    public IEnumerable<ForeignKeyConstraint> ForeignKeys()
    {
        return Tables.SelectMany(t => t.Constraints.OfType<ForeignKeyConstraint>());
    }

    /// <summary>
    /// Finds the tables that have an index (plain, or a unique key other than the primary key) of a given name.
    /// </summary>
    /// <param name="name">
    /// A string containing the index's name.
    /// </param>
    /// <param name="table">The table to look in; null for every table.</param>
    /// <returns>
    /// The tables.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// <paramref name="table"/> is given and does not exist.
    /// </exception>
    public DataTable[] IndexOwners(string name, string? table)
    {
        if (table is null)
        {
            return Tables.Where(x => x.HasIndex(name)).ToArray();
        }

        DataTable owner = Get(table);
        return owner.HasIndex(name) ? [owner] : [];
    }
}
