namespace Provident.Foundations.NetDb.Syntax.Definitions;

/// <summary>
/// Represents a unique-key definition on one or more table columns.
/// </summary>
/// <remarks>
/// The parser records the optional constraint name and the columns whose values form the
/// key, for example <c>UNIQUE (email)</c>. A key-definition visitor uses this node when
/// creating or altering a table to apply the uniqueness constraint.
/// </remarks>
/// <param name="Line">The line on which the key is declared.</param>
/// <param name="Name">The key's name, or null for <c>table_columns_key</c>.</param>
/// <param name="Columns">The key's columns.</param>
internal sealed record UniqueKeyDefinition(int Line, string? Name, IReadOnlyList<string> Columns) : KeyDefinition(Line, Name, Columns)
{
    /// <inheritdoc/>
    public override void Accept(IKeyDefinitionVisitor visitor) => visitor.Visit(this);
}
