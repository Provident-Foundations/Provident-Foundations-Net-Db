using System.Data;
using Provident.Foundations.NetDb.Schema;
using Provident.Foundations.NetDb.Syntax;
using Provident.Foundations.NetDb.Syntax.Actions;
using Provident.Foundations.NetDb.Syntax.Definitions;
using Provident.Foundations.NetDb.Syntax.Statements;

namespace Provident.Foundations.NetDb.Execution;

/// <summary>
/// Runs the statements that define the schema, through the schema methods.
/// </summary>
/// <remarks>
/// Each statement becomes a series of calls on <see cref="IDatabaseSchema"/>, inside the write
/// the script runs in, so a failure part-way undoes the whole script.
/// </remarks>
/// <param name="catalog">The tables, for the lookups the statements' options need.</param>
/// <param name="schema">Carries out the changes.</param>
internal sealed class DefinitionExecutor(Catalog catalog, IDatabaseSchema schema) : IAlterTableActionVisitor, IKeyDefinitionVisitor
{
    /// <summary>
    /// The name of the table that the actions and keys being visited belong to.
    /// </summary>
    private string table = "";

    /// <summary>
    /// Runs CREATE TABLE.
    /// </summary>
    /// <param name="s">The statement.</param>
    /// <exception cref="FormatException">
    /// A default is not a value of its column's type.
    /// </exception>
    public void Create(CreateTableStatement s)
    {
        DataTable created = new DataTable(s.Name);
        foreach (ColumnDefinition definition in s.Columns)
        {
            if (created.FindColumn(definition.Name) is not null)
            {
                throw new InvalidOperationException($"Column '{definition.Name}' appears twice in table '{s.Name}'.");
            }

            created.Columns.Add(NewColumn(definition));
        }
        if (s.IfNotExists && catalog.Find(s.Name) is not null)
        {
            return;
        }

        schema.Add(created);
        AddKeys(s.Name, s.Keys);
    }

    /// <summary>
    /// Runs DROP TABLE.
    /// </summary>
    /// <remarks>
    /// Tables listed together may reference one another without CASCADE, as in PostgreSQL.
    /// </remarks>
    /// <param name="s">The statement.</param>
    public void Drop(DropTableStatement s)
    {
        foreach (string name in s.Names)
        {
            if (catalog.Find(name) is not { } t)
            {
                if (s.IfExists)
                {
                    continue;
                }

                throw new InvalidOperationException($"Table '{name}' does not exist.");
            }
            bool referencedOnlyByListed = catalog.ForeignKeys().Where(fk => fk.RelatedTable == t)
                .All(fk => s.Names.Contains(fk.Table!.TableName, StringComparer.OrdinalIgnoreCase));
            schema.DropTable(name, s.Cascade || referencedOnlyByListed);
        }
    }

    /// <summary>
    /// Runs ALTER TABLE, one action after another.
    /// </summary>
    /// <param name="s">The statement.</param>
    public void Alter(AlterTableStatement s)
    {
        table = catalog.Get(s.Table).TableName;
        foreach (AlterTableAction action in s.Actions)
        {
            action.Accept(this);
        }
    }

    /// <summary>
    /// Runs CREATE INDEX.
    /// </summary>
    /// <param name="s">The statement.</param>
    public void CreateIndex(CreateIndexStatement s)
    {
        if (s.IfNotExists && s.Name is not null && catalog.IndexOwners(s.Name, s.Table).Length > 0)
        {
            return;
        }

        schema.CreateIndex(s.Name, s.Table, s.Unique, [.. s.Columns]);
    }

    /// <summary>
    /// Runs DROP INDEX.
    /// </summary>
    /// <param name="s">The statement.</param>
    public void DropIndex(DropIndexStatement s)
    {
        if (s.IfExists && catalog.IndexOwners(s.Name, s.Table).Length == 0)
        {
            return;
        }

        schema.DropIndex(s.Name, s.Table);
    }

    /// <summary>
    /// Runs COMMENT ON, which stores or removes the description of a table or column.
    /// </summary>
    /// <param name="s">The statement.</param>
    public void Comment(CommentStatement s) => schema.SetDescription(s.Table, s.Column, s.Text);

    /// <inheritdoc/>
    public void Visit(AddColumnAction action)
    {
        schema.AddColumn(table, NewColumn(action.Column));
        AddKeys(table, action.Keys);
    }

    /// <inheritdoc/>
    public void Visit(AddKeyAction action) => AddKeys(table, [action.Key]);

    /// <inheritdoc/>
    public void Visit(DropAction action)
    {
        DataTable t = catalog.Get(table);
        bool isColumn = action.Target == DropTarget.Column || (action.Target == DropTarget.Either && t.FindColumn(action.Name) is not null);
        if (action.IfExists && (isColumn ? (object?)t.FindColumn(action.Name) : t.FindConstraint(action.Name)) is null)
        {
            return;
        }

        if (isColumn)
        {
            schema.DropColumn(table, action.Name);
        }
        else
        {
            schema.DropConstraint(table, action.Name);
        }
    }

    /// <inheritdoc/>
    public void Visit(ChangeColumnTypeAction action)
    {
        string column = catalog.Get(table).ColumnNamed(action.Column).ColumnName;
        schema.ChangeColumnType(table, column, action.Type.ClrType, action.Type.MaxLength);
        if (action.AllowNull is { } allowNull)
        {
            schema.SetColumnNullable(table, column, allowNull);
        }
    }

    /// <inheritdoc/>
    public void Visit(SetNullabilityAction action) =>
        schema.SetColumnNullable(table, catalog.Get(table).ColumnNamed(action.Column).ColumnName, action.AllowNull);

    /// <inheritdoc/>
    public void Visit(SetDefaultAction action)
    {
        DataColumn c = catalog.Get(table).ColumnNamed(action.Column);
        schema.SetColumnDefault(table, c.ColumnName, ColumnDefaults.Convert(action.Default, c.DataType, action.Line));
    }

    /// <inheritdoc/>
    /// <remarks>
    /// The column becomes nullable unless the definition says NOT NULL, as in MySQL, except a
    /// primary key column, which stays NOT NULL.
    /// </remarks>
    public void Visit(ModifyColumnAction action)
    {
        ColumnDefinition definition = action.Column;
        object defaultValue = definition.Default is { } raw ? ColumnDefaults.Convert(raw, definition.Type.ClrType, definition.Line) : DBNull.Value;
        DataTable t = catalog.Get(table);
        DataColumn c = t.ColumnNamed(definition.Name);
        if (definition.Identity != c.AutoIncrement)
        {
            throw new InvalidOperationException($"MODIFY cannot add or remove IDENTITY on column '{c.ColumnName}'.");
        }

        string column = c.ColumnName;
        schema.ChangeColumnType(table, column, definition.Type.ClrType, definition.Type.MaxLength);
        schema.SetColumnNullable(table, column, definition.AllowNull && !t.PrimaryKey.Contains(t.ColumnNamed(column)));
        schema.SetColumnDefault(table, column, defaultValue);
        AddKeys(table, action.Keys);
    }

    /// <inheritdoc/>
    public void Visit(RenameTableAction action)
    {
        schema.RenameTable(table, action.NewName);
        table = action.NewName;
    }

    /// <inheritdoc/>
    public void Visit(RenameColumnAction action) => schema.RenameColumn(table, action.Column, action.NewName);

    /// <inheritdoc/>
    public void Visit(PrimaryKeyDefinition key) => schema.SetPrimaryKey(table, key.Name, [.. key.Columns]);

    /// <inheritdoc/>
    public void Visit(UniqueKeyDefinition key) => schema.AddUnique(table, key.Name, [.. key.Columns]);

    /// <inheritdoc/>
    public void Visit(ForeignKeyDefinition key) =>
        schema.AddForeignKey(key.Name, table, [.. key.Columns], key.Parent, key.ParentColumns is { } parent ? [.. parent] : null,
            key.OnDelete, key.OnUpdate);

    /// <summary>
    /// Adds keys to a table, in order.
    /// </summary>
    /// <param name="tableName">The table's name.</param>
    /// <param name="keys">The keys.</param>
    private void AddKeys(string tableName, IEnumerable<KeyDefinition> keys)
    {
        table = tableName;
        foreach (KeyDefinition key in keys)
        {
            key.Accept(this);
        }
    }

    /// <summary>
    /// Makes the column that a definition describes, not yet in a table.
    /// </summary>
    /// <param name="definition">The definition.</param>
    /// <returns>
    /// The column, with its null rule, identity and default set.
    /// </returns>
    /// <exception cref="FormatException">
    /// The default is not a value of the column's type.
    /// </exception>
    private static DataColumn NewColumn(ColumnDefinition definition)
    {
        Type type = definition.Type.ClrType;
        DataColumn column = new DataColumn(definition.Name, type) { AllowDBNull = definition.AllowNull };
        if (type == typeof(string))
        {
            column.MaxLength = definition.Type.MaxLength;
        }

        if (definition.Identity)
        {
            column.AutoIncrement = true;
            if (definition.Increment is { } increment)
            {
                column.AutoIncrementSeed = increment.Seed;
                column.AutoIncrementStep = increment.Step;
            }
        }
        if (definition.Default is { } raw && ColumnDefaults.Convert(raw, type, definition.Line) is var value and not DBNull)
        {
            column.DefaultValue = value;
        }

        return column;
    }
}
