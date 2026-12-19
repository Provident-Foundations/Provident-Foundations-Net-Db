using System.Data;

namespace NetDb.Management.Studio.TableDesigner;

/// <summary>
/// The design of a foreign key: a relationship from this table to a parent table.
/// </summary>
public sealed class ForeignKeyDesign
{
    #region Public Properties
    /// <summary>
    /// Gets or sets the key's name in the saved table; null for a key that has not been saved.
    /// </summary>
    public string? OriginalName
    {
        get; set;
    }

    /// <summary>
    /// Gets or sets the key's name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets the names of this table's columns.
    /// </summary>
    public List<string> Columns { get; } = [];

    /// <summary>
    /// Gets or sets the name of the parent table.
    /// </summary>
    public string ParentTable { get; set; } = string.Empty;

    /// <summary>
    /// Gets the names of the parent's columns, in the order of <see cref="Columns"/>.
    /// </summary>
    public List<string> ParentColumns { get; } = [];

    /// <summary>
    /// Gets or sets what deleting a parent row does to this table's rows.
    /// </summary>
    public Rule DeleteRule { get; set; } = Rule.None;

    /// <summary>
    /// Gets or sets what changing a parent key does to this table's rows.
    /// </summary>
    public Rule UpdateRule { get; set; } = Rule.None;
    #endregion

    #region Public Methods / Functions
    /// <summary>
    /// Copies the key.
    /// </summary>
    /// <returns>The copy.</returns>
    public ForeignKeyDesign Clone()
    {
        var copy = new ForeignKeyDesign
        {
            OriginalName = OriginalName,
            Name = Name,
            ParentTable = ParentTable,
            DeleteRule = DeleteRule,
            UpdateRule = UpdateRule,
        };
        copy.Columns.AddRange(Columns);
        copy.ParentColumns.AddRange(ParentColumns);
        return copy;
    }
    #endregion
}
