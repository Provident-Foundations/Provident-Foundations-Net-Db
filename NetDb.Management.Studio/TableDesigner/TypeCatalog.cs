using Provident.Foundations.Common;

namespace NetDb.Management.Studio.TableDesigner;

/// <summary>
/// The kind of type name the designer shows.
/// </summary>
public enum TypeNaming
{
    /// <summary>SQL type names, such as <c>VARCHAR</c>.</summary>
    Sql,

    /// <summary>.NET type names, such as <c>String</c>.</summary>
    DotNet,
}

/// <summary>
/// A column type that the designer offers.
/// </summary>
/// <param name="SqlName">The name used in SQL, such as <c>VARCHAR</c>.</param>
/// <param name="FriendlyName">The plain-language name, such as <c>Text</c>.</param>
/// <param name="ClrType">The .NET type that stores the values.</param>
/// <param name="HasLength">True when the type has a length limit.</param>
/// <param name="IsInteger">True when the type can be an identity.</param>
public sealed record SqlTypeInfo(string SqlName, string FriendlyName, Type ClrType, bool HasLength, bool IsInteger)
{
    /// <summary>
    /// Gets the text shown in the type column: the SQL name with the friendly name.
    /// </summary>
    public string DisplayName => DisplayNameFor(TypeNaming.Sql);

    /// <summary>
    /// Gets the .NET name of the type that stores the values, such as <c>String</c>.
    /// </summary>
    public string DotNetName => ClrType.Name;

    /// <summary>
    /// Gets the text shown in the type column for a kind of type name.
    /// </summary>
    /// <param name="naming">The kind of type name.</param>
    /// <returns>The type name followed by the friendly name.</returns>
    public string DisplayNameFor(TypeNaming naming) => $"{NameFor(naming)}  ({FriendlyName})";

    /// <summary>
    /// Gets the type's name for a kind of type name.
    /// </summary>
    /// <param name="naming">The kind of type name.</param>
    /// <returns>The SQL name or the .NET name.</returns>
    public string NameFor(TypeNaming naming) => naming == TypeNaming.DotNet ? DotNetName : SqlName;

    /// <inheritdoc/>
    public override string ToString() => SqlName;
}

/// <summary>
/// The column types the designer offers, with the friendly name, SQL name and .NET type of each.
/// </summary>
public static class TypeCatalog
{
    private static TypeNaming _naming = TypeNaming.Sql;

    #region Public Events
    /// <summary>
    /// Raised when <see cref="Naming"/> changes.
    /// </summary>
    public static event EventHandler? NamingChanged;
    #endregion

    #region Public Properties
    /// <summary>
    /// Gets the types, in the order the type list shows them.
    /// </summary>
    public static IReadOnlyList<SqlTypeInfo> All
    {
        get;
    } =
    [
        new("VARCHAR", "Text", typeof(string), HasLength: true, IsInteger: false),
        new("INT", "Whole number", typeof(int), HasLength: false, IsInteger: true),
        new("BIGINT", "Large whole number", typeof(long), HasLength: false, IsInteger: true),
        new("SMALLINT", "Small whole number", typeof(short), HasLength: false, IsInteger: true),
        new("TINYINT", "Tiny whole number", typeof(byte), HasLength: false, IsInteger: true),
        new("DECIMAL", "Decimal number", typeof(decimal), HasLength: false, IsInteger: false),
        new("REAL", "Single-precision number", typeof(float), HasLength: false, IsInteger: false),
        new("DOUBLE PRECISION", "Double-precision number", typeof(double), HasLength: false, IsInteger: false),
        new("BIT", "Yes/No", typeof(bool), HasLength: false, IsInteger: false),
        new("DATETIME", "Date and time", typeof(DateTime), HasLength: false, IsInteger: false),
        new("DATE", "Date", typeof(DateOnly), HasLength: false, IsInteger: false),
        new("TIME", "Time", typeof(Time), HasLength: false, IsInteger: false),
        new("UNIQUEIDENTIFIER", "GUID", typeof(Guid), HasLength: false, IsInteger: false),
    ];

    /// <summary>
    /// Gets the type new columns start with.
    /// </summary>
    public static SqlTypeInfo Default => All[0];

    /// <summary>
    /// Gets or sets the kind of type name shown in designers. Changing it raises <see cref="NamingChanged"/>.
    /// </summary>
    public static TypeNaming Naming
    {
        get => _naming;
        set
        {
            if (_naming != value)
            {
                _naming = value;
                NamingChanged?.Invoke(null, EventArgs.Empty);
            }
        }
    }
    #endregion

    #region Public Methods / Functions
    /// <summary>
    /// Finds a type by its SQL name, .NET name, friendly name or the text shown in the list.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The type, or null.</returns>
    public static SqlTypeInfo? Find(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        string trimmed = text.Trim();
        return All.FirstOrDefault(t => t.SqlName.Equals(trimmed, StringComparison.OrdinalIgnoreCase)
                                       || t.DotNetName.Equals(trimmed, StringComparison.OrdinalIgnoreCase)
                                       || t.FriendlyName.Equals(trimmed, StringComparison.OrdinalIgnoreCase)
                                       || t.DisplayNameFor(TypeNaming.Sql).Equals(trimmed, StringComparison.OrdinalIgnoreCase)
                                       || t.DisplayNameFor(TypeNaming.DotNet).Equals(trimmed, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Gets the type that stores a .NET type.
    /// </summary>
    /// <param name="type">The .NET type.</param>
    /// <returns>The type.</returns>
    /// <exception cref="NotSupportedException">The type has no SQL type name.</exception>
    public static SqlTypeInfo For(Type type) =>
        All.FirstOrDefault(t => t.ClrType == type) ?? throw new NotSupportedException($"{type.Name} has no SQL type name.");
    #endregion
}
