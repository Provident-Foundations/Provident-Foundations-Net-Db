using Provident.Foundations.NetDb.Syntax.Definitions;

namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// Carries out each kind of key definition: one method per kind.
/// </summary>
internal interface IKeyDefinitionVisitor
{
    /// <summary>
    /// Carries out a primary key.
    /// </summary>
    /// <param name="key">The key.</param>
    void Visit(PrimaryKeyDefinition key);

    /// <summary>
    /// Carries out a unique key.
    /// </summary>
    /// <param name="key">The key.</param>
    void Visit(UniqueKeyDefinition key);

    /// <summary>
    /// Carries out a foreign key.
    /// </summary>
    /// <param name="key">The key.</param>
    void Visit(ForeignKeyDefinition key);
}
