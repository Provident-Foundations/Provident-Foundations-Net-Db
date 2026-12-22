namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// Represents a column definition in a table-creation or table-alteration statement.
/// </summary>
/// <remarks>
/// The parser records the column's name, mapped type, nullability, identity settings,
/// and default for use when the schema change is applied. For example,
/// <c>id INT NOT NULL</c> describes a required integer column.
/// <code>
/// column := name type [CONSTRAINT name] { NULL | NOT NULL | IDENTITY [( seed, step )] | DEFAULT literal
///         | PRIMARY KEY [CLUSTERED | NONCLUSTERED] | UNIQUE [CLUSTERED | NONCLUSTERED] | CHECK ( ... )
///         | REFERENCES parent [( c, ... )] [ON DELETE rule] [ON UPDATE rule] }...
/// </code>
/// The keys that a column declares become <see cref="KeyDefinition"/>s of the statement, since
/// they need the table to exist. CHECK is read and dropped.
/// </remarks>
/// <param name="Line">The line on which the definition starts, for errors in its default.</param>
/// <param name="Name">The column's name.</param>
/// <param name="Type">The column's type.</param>
internal sealed record ColumnDefinition(int Line, string Name, ColumnType Type)
{
    /// <summary>
    /// False for NOT NULL and IDENTITY, unless a later NULL says otherwise.
    /// </summary>
    public bool AllowNull { get; init; } = true;

    /// <summary>
    /// True when the column numbers its rows itself.
    /// </summary>
    public bool Identity
    {
        get; init;
    }

    /// <summary>
    /// The identity's seed and step, when given.
    /// </summary>
    public (long Seed, long Step)? Increment
    {
        get; init;
    }

    /// <summary>
    /// The default as written: <c>'text'</c>, <c>-5</c>, <c>NULL</c>, ...; null when there is none.
    /// </summary>
    public string? Default
    {
        get; init;
    }
}
