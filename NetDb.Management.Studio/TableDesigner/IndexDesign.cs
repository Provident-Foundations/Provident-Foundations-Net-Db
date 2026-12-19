namespace NetDb.Management.Studio.TableDesigner;

/// <summary>
/// The design of an index, which is either a plain index or a unique key.
/// </summary>
public sealed class IndexDesign
{
    #region Public Properties
    /// <summary>
    /// Gets or sets the index's name in the saved table; null for an index that has not been saved.
    /// </summary>
    public string? OriginalName
    {
        get; set;
    }

    /// <summary>
    /// Gets or sets the index's name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets a value indicating whether the index refuses repeated values.
    /// </summary>
    public bool IsUnique
    {
        get; set;
    }

    /// <summary>
    /// Gets the names of the indexed columns, in order.
    /// </summary>
    public List<string> Columns { get; } = [];
    #endregion

    #region Public Methods / Functions
    /// <summary>
    /// Copies the index.
    /// </summary>
    /// <returns>The copy.</returns>
    public IndexDesign Clone()
    {
        var copy = new IndexDesign { OriginalName = OriginalName, Name = Name, IsUnique = IsUnique };
        copy.Columns.AddRange(Columns);
        return copy;
    }
    #endregion
}
