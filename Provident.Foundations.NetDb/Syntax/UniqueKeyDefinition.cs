namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// A unique key.
/// </summary>
/// <param name="Line">The line on which the key is declared.</param>
/// <param name="Name">The key's name, or null for <c>table_columns_key</c>.</param>
/// <param name="Columns">The key's columns.</param>
internal sealed record UniqueKeyDefinition(int Line, string? Name, IReadOnlyList<string> Columns) : KeyDefinition(Line, Name, Columns)
{
    /// <inheritdoc/>
    public override void Accept(IKeyDefinitionVisitor visitor) => visitor.Visit(this);
}
