namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// A primary, unique or foreign key, declared with a table, with one of its columns, or by
/// ALTER TABLE ... ADD.
/// </summary>
/// <remarks>
/// Derived records retain the key's columns and any kind-specific information for a
/// key-definition visitor to apply. For example, <c>PRIMARY KEY (id)</c> identifies
/// the primary-key columns in a table definition.
/// <code>
/// key  := [CONSTRAINT name] { PRIMARY KEY [CLUSTERED | NONCLUSTERED] ( c, ... )
///                           | UNIQUE [CLUSTERED | NONCLUSTERED] ( c, ... )
///                           | FOREIGN KEY ( c, ... ) REFERENCES parent [( c, ... )] [ON DELETE rule] [ON UPDATE rule]
///                           | CHECK ( ... ) }
/// rule := CASCADE | SET NULL | SET DEFAULT | NO ACTION | RESTRICT
/// </code>
/// CHECK is read and dropped.
/// </remarks>
/// <param name="Line">The line on which the key is declared.</param>
/// <param name="Name">The key's name, or null to have one made up.</param>
/// <param name="Columns">The key's columns, in the table that declares it.</param>
internal abstract record KeyDefinition(int Line, string? Name, IReadOnlyList<string> Columns)
{
    /// <summary>
    /// Hands the key to the visitor method for its kind.
    /// </summary>
    /// <param name="visitor">The visitor.</param>
    public abstract void Accept(IKeyDefinitionVisitor visitor);
}
