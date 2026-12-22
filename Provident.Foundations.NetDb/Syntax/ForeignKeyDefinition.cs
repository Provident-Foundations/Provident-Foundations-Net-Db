using System.Data;

namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// Represents a foreign key linking child columns to a parent table's key.
/// </summary>
/// <remarks>
/// A definition such as <c>FOREIGN KEY (parent_id) REFERENCES parent (id)</c> records
/// the participating columns and the rules for parent updates and deletes. The key visitor
/// uses this information when applying a table definition or alteration.
/// </remarks>
/// <param name="Line">The line on which the key is declared.</param>
/// <param name="Name">The key's name, or null for <c>table_columns_fkey</c>.</param>
/// <param name="Columns">The child's columns.</param>
/// <param name="Parent">The parent table's name.</param>
/// <param name="ParentColumns">The parent's columns, or null for its primary key.</param>
/// <param name="OnDelete">What deleting a parent row does to its children.</param>
/// <param name="OnUpdate">What changing a parent's key does to its children.</param>
internal sealed record ForeignKeyDefinition(int Line, string? Name, IReadOnlyList<string> Columns, string Parent,
    IReadOnlyList<string>? ParentColumns, Rule OnDelete, Rule OnUpdate) : KeyDefinition(Line, Name, Columns)
{
    /// <inheritdoc/>
    public override void Accept(IKeyDefinitionVisitor visitor) => visitor.Visit(this);
}
