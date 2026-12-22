namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// Represents a table's primary-key definition.
/// </summary>
/// <remarks>
/// The parser records the key's optional name and columns, for example
/// <c>PRIMARY KEY (id)</c>. A key-definition visitor uses the node when creating
/// or altering the table.
/// </remarks>
/// <param name="Line">The line on which the key is declared.</param>
/// <param name="Name">The key's name, or null for <c>table_pkey</c>.</param>
/// <param name="Columns">The key's columns.</param>
internal sealed record PrimaryKeyDefinition(int Line, string? Name, IReadOnlyList<string> Columns) : KeyDefinition(Line, Name, Columns)
{
    /// <inheritdoc/>
    public override void Accept(IKeyDefinitionVisitor visitor) => visitor.Visit(this);
}
