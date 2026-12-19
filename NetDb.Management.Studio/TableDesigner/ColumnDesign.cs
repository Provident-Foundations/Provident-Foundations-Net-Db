namespace NetDb.Management.Studio.TableDesigner;

/// <summary>
/// The design of one column: what the designer's grid and properties pane edit.
/// </summary>
public sealed class ColumnDesign
{
    #region Public Constants
    /// <summary>
    /// The length a new text column starts with.
    /// </summary>
    public const int DefaultLength = 255;
    #endregion

    #region Public Properties
    /// <summary>
    /// Gets or sets the column's name in the saved table; null for a column that has not been saved.
    /// </summary>
    public string? OriginalName
    {
        get; set;
    }

    /// <summary>
    /// Gets or sets the column's name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the column's type.
    /// </summary>
    public SqlTypeInfo Type { get; set; } = TypeCatalog.Default;

    /// <summary>
    /// Gets or sets the longest text the column holds, or -1 for no limit. Only text columns use it.
    /// </summary>
    public int Length { get; set; } = DefaultLength;

    /// <summary>
    /// Gets or sets a value indicating whether the column accepts nulls.
    /// </summary>
    public bool AllowNull { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether the column numbers its own rows.
    /// </summary>
    public bool Identity
    {
        get; set;
    }

    /// <summary>
    /// Gets or sets the first number an identity column gives.
    /// </summary>
    public long Seed { get; set; } = 1;

    /// <summary>
    /// Gets or sets the amount an identity column adds for each row.
    /// </summary>
    public long Step { get; set; } = 1;

    /// <summary>
    /// Gets or sets the default value as typed, without quotes; null or empty for none.
    /// </summary>
    public string? Default
    {
        get; set;
    }

    /// <summary>
    /// Gets or sets the column's description.
    /// </summary>
    public string? Description
    {
        get; set;
    }

    /// <summary>
    /// Gets or sets a value indicating whether the column is part of the primary key.
    /// </summary>
    public bool IsPrimaryKey
    {
        get; set;
    }

    /// <summary>
    /// Gets a value indicating whether the column has not been saved.
    /// </summary>
    public bool IsNew => OriginalName is null;
    #endregion

    #region Public Methods / Functions
    /// <summary>
    /// Copies the column.
    /// </summary>
    /// <returns>The copy.</returns>
    public ColumnDesign Clone() => (ColumnDesign)MemberwiseClone();

    /// <summary>
    /// Gets the type as SQL writes it, such as <c>VARCHAR(50)</c>.
    /// </summary>
    /// <returns>The type text.</returns>
    public string TypeText() => Type.HasLength ? $"{Type.SqlName}({(Length < 0 ? "MAX" : Length.ToString(System.Globalization.CultureInfo.InvariantCulture))})" : Type.SqlName;

    /// <summary>
    /// Tells whether another column has the same type and, for text, the same length.
    /// </summary>
    /// <param name="other">The other column.</param>
    /// <returns>True when they match.</returns>
    public bool SameTypeAs(ColumnDesign other) => Type == other.Type && (!Type.HasLength || Length == other.Length);

    /// <summary>
    /// Tells whether the column's values have to be converted when it changes to another column's type.
    /// </summary>
    /// <param name="other">The other column.</param>
    /// <returns>True when the .NET type differs.</returns>
    public bool IsRetypedFrom(ColumnDesign other) => Type.ClrType != other.Type.ClrType;
    #endregion
}
