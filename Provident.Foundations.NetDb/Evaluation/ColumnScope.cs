using System.Data;
using Provident.Foundations.NetDb.Syntax;

namespace Provident.Foundations.NetDb.Evaluation;

/// <summary>
/// One of the tables that a joined row is made of.
/// </summary>
/// <param name="Source">The table, which defines the names and types of its columns.</param>
/// <param name="Alias">The table's alias in the statement, or null.</param>
/// <param name="Offset">The position, in the joined table, of the table's first column.</param>
internal sealed record ScopeSource(DataTable Source, string? Alias, int Offset);

/// <summary>
/// The table that column names refer to, and the names that may qualify them.
/// </summary>
/// <param name="Table">The table rows are read from, or null when the statement reads none.</param>
/// <param name="Alias">Another name that may qualify its columns, or null.</param>
/// <param name="Pseudo">True to let INSERTED and DELETED qualify them, as in an OUTPUT clause.</param>
/// <param name="Sources">For a join, the tables that <paramref name="Table"/> is made of; null for a single table.</param>
internal sealed record ColumnScope(DataTable? Table, string? Alias = null, bool Pseudo = false, IReadOnlyList<ScopeSource>? Sources = null)
{
    /// <summary>
    /// The scope of an expression that reads no table.
    /// </summary>
    public static readonly ColumnScope None = new((DataTable?)null);

    /// <summary>
    /// The tables that the scope's columns come from.
    /// </summary>
    private IReadOnlyList<ScopeSource> Parts
    {
        get
        {
            if (Sources is not null)
            {
                return Sources;
            }

            return Table is null ? [] : [new ScopeSource(Table, Alias, 0)];
        }
    }

    /// <summary>
    /// Tells whether a reference names a column of one of the scope's tables.
    /// </summary>
    /// <param name="reference">The reference; not <c>*</c>.</param>
    /// <returns>
    /// True when the qualifier, if any, names a table of the scope and that table has the column.
    /// </returns>
    public bool Contains(ColumnReference reference)
    {
        if (Table is null)
        {
            return false;
        }

        if (reference.Qualifier is { } qualifier && !IsPseudoName(qualifier)
            && !Parts.Any(part => qualifier.Equals(part.Alias, StringComparison.OrdinalIgnoreCase)
                                  || qualifier.Equals(part.Source.TableName, StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }

        return Candidates(reference.Qualifier).Any(part => part.Source.Columns[reference.Name] is not null);
    }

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
        DataTable table = Table
            ?? throw new InvalidOperationException($"Column '{reference.Name}' cannot be used here: there is no table to take it from.");
        bool before = Check(reference.Qualifier);
        List<ScopeSource> named = Candidates(reference.Qualifier);
        List<(ScopeSource Part, DataColumn Column)> found = new List<(ScopeSource Part, DataColumn Column)>();
        foreach (ScopeSource part in named)
        {
            if (part.Source.Columns[reference.Name] is { } column)
            {
                found.Add((part, column));
            }
        }

        return found.Count switch
        {
            0 => throw Missing(reference.Name, named),
            1 => (table.Columns[found[0].Part.Offset + found[0].Column.Ordinal], before),
            _ => throw new InvalidOperationException($"Column '{reference.Name}' is in more than one table; qualify it with a table name or alias."),
        };
    }

    /// <summary>
    /// Lists the columns that <c>*</c> or <c>t.*</c> stands for.
    /// </summary>
    /// <param name="star">The star.</param>
    /// <returns>
    /// The names and columns, in order, and whether they read values from before the change (DELETED.*).
    /// </returns>
    /// <exception cref="FormatException">
    /// There is no table.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The qualifier does not name a table.
    /// </exception>
    public (IReadOnlyList<(string Name, DataColumn Column)> Columns, bool Before) Expand(ColumnReference star)
    {
        DataTable table = Table ?? throw new FormatException($"Line {star.Line}: * needs a FROM clause.");
        bool before = Check(star.Qualifier);
        List<(string Name, DataColumn Column)> columns = new List<(string Name, DataColumn Column)>();
        foreach (ScopeSource part in Candidates(star.Qualifier))
        {
            foreach (DataColumn column in part.Source.Columns)
            {
                columns.Add((column.ColumnName, table.Columns[part.Offset + column.Ordinal]));
            }
        }

        return (columns, before);
    }

    /// <summary>
    /// Finds the tables that a qualifier, or the lack of one, refers to.
    /// </summary>
    /// <remarks>
    /// An alias is preferred to a table name, so that a table can be joined to itself.
    /// </remarks>
    /// <param name="qualifier">The qualifier, or null.</param>
    /// <returns>
    /// The tables: all of them without a qualifier or for INSERTED and DELETED, otherwise the one named.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The qualifier names more than one table.
    /// </exception>
    private List<ScopeSource> Candidates(string? qualifier)
    {
        if (qualifier is null || IsPseudoName(qualifier))
        {
            return Parts.ToList();
        }

        List<ScopeSource> byAlias = Parts.Where(part => qualifier.Equals(part.Alias, StringComparison.OrdinalIgnoreCase)).ToList();
        List<ScopeSource> named = byAlias.Count > 0
            ? byAlias
            : Parts.Where(part => qualifier.Equals(part.Source.TableName, StringComparison.OrdinalIgnoreCase)).ToList();
        return named.Count > 1
            ? throw new InvalidOperationException($"'{qualifier}' names more than one table; give each table its own alias.")
            : named;
    }

    /// <summary>
    /// Tells whether a qualifier is INSERTED or DELETED, where those are allowed.
    /// </summary>
    /// <param name="qualifier">The qualifier.</param>
    /// <returns>
    /// True when the scope allows the qualifier and it is one of those two names.
    /// </returns>
    private bool IsPseudoName(string qualifier) =>
        Pseudo && (qualifier.Equals("INSERTED", StringComparison.OrdinalIgnoreCase) || qualifier.Equals("DELETED", StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Checks a qualifier and tells whether it is DELETED.
    /// </summary>
    /// <param name="qualifier">The qualifier, or null.</param>
    /// <returns>
    /// True for DELETED where that is allowed.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The qualifier names neither a table, its alias, nor an allowed INSERTED or DELETED.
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

        bool known = IsPseudoName(qualifier)
                     || Parts.Any(part => qualifier.Equals(part.Alias, StringComparison.OrdinalIgnoreCase)
                                          || qualifier.Equals(part.Source.TableName, StringComparison.OrdinalIgnoreCase));
        return known ? false : throw new InvalidOperationException($"Unknown table '{qualifier}'.");
    }

    /// <summary>
    /// The error for a column that none of the tables has.
    /// </summary>
    /// <param name="name">The column's name.</param>
    /// <param name="named">The tables searched.</param>
    /// <returns>
    /// The exception to throw.
    /// </returns>
    private static InvalidOperationException Missing(string name, IReadOnlyList<ScopeSource> named) => new(named.Count == 1
        ? $"Column '{name}' does not exist in table '{named[0].Source.TableName}'."
        : $"Column '{name}' does not exist in any table of the FROM clause.");
}
