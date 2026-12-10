using System.Data;
using Provident.Foundations.NetDb.Syntax;

namespace Provident.Foundations.NetDb.Evaluation;

/// <summary>
/// The table that column names refer to, and the names that may qualify them.
/// </summary>
/// <param name="Table">The table, or null when the statement reads none.</param>
/// <param name="Alias">Another name that may qualify its columns, or null.</param>
/// <param name="Pseudo">True to let INSERTED and DELETED qualify them, as in an OUTPUT clause.</param>
internal sealed record ColumnScope(DataTable? Table, string? Alias = null, bool Pseudo = false)
{
    /// <summary>
    /// The scope of an expression that reads no table.
    /// </summary>
    public static readonly ColumnScope None = new((DataTable?)null);

    /// <summary>
    /// Finds the column a reference names.
    /// </summary>
    /// <param name="reference">The reference; not <c>*</c>.</param>
    /// <returns>
    /// The column, and whether the reference reads its value from before the change (DELETED).
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// There is no table, the qualifier does not name it, or it has no such column.
    /// </exception>
    public (DataColumn Column, bool Before) Resolve(ColumnReference reference)
    {
        DataTable table = RequireTable(reference);
        bool before = Check(reference.Qualifier);
        DataColumn column = table.Columns[reference.Name]
            ?? throw new InvalidOperationException($"Column '{reference.Name}' does not exist in table '{table.TableName}'.");
        return (column, before);
    }

    /// <summary>
    /// Lists the columns that <c>*</c> or <c>t.*</c> stands for.
    /// </summary>
    /// <param name="star">The star.</param>
    /// <returns>
    /// The table's columns, in order, and whether they read values from before the change (DELETED.*).
    /// </returns>
    /// <exception cref="FormatException">
    /// There is no table.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The qualifier does not name the table.
    /// </exception>
    public (IEnumerable<DataColumn> Columns, bool Before) Expand(ColumnReference star)
    {
        if (Table is null)
        {
            throw new FormatException($"Line {star.Line}: * needs a FROM clause.");
        }

        return (Table.Columns.Cast<DataColumn>(), Check(star.Qualifier));
    }

    /// <summary>
    /// Gets the table, which a reference needs.
    /// </summary>
    /// <param name="reference">The reference, for the error message.</param>
    /// <returns>
    /// The table.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// There is no table.
    /// </exception>
    private DataTable RequireTable(ColumnReference reference) => Table
        ?? throw new InvalidOperationException($"Column '{reference.Name}' cannot be used here: there is no table to take it from.");

    /// <summary>
    /// Checks a qualifier and tells whether it is DELETED.
    /// </summary>
    /// <param name="qualifier">The qualifier, or null.</param>
    /// <returns>
    /// True for DELETED where that is allowed.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The qualifier names neither the table, its alias, nor an allowed INSERTED or DELETED.
    /// </exception>
    private bool Check(string? qualifier)
    {
        if (qualifier is null)
        {
            return false;
        }

        if (Pseudo && qualifier.Equals("DELETED", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        bool known = qualifier.Equals(Alias, StringComparison.OrdinalIgnoreCase)
                     || qualifier.Equals(Table!.TableName, StringComparison.OrdinalIgnoreCase)
                     || (Pseudo && qualifier.Equals("INSERTED", StringComparison.OrdinalIgnoreCase));
        return known ? false : throw new InvalidOperationException($"Unknown table '{qualifier}'.");
    }
}
