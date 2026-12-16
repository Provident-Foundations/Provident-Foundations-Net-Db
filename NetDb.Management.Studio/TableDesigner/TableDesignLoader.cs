using System.Data;
using Provident.Foundations.NetDb;

namespace NetDb.Management.Studio.TableDesigner;

/// <summary>
/// Reads the design of an existing table from a database.
/// </summary>
public static class TableDesignLoader
{
    #region Public Methods / Functions
    /// <summary>
    /// Starts the design of a table that does not exist yet.
    /// </summary>
    /// <param name="name">The table's name.</param>
    /// <returns>A design with one identity column, <c>Id</c>, as the primary key.</returns>
    public static TableDesign CreateNew(string name)
    {
        var design = new TableDesign { Name = name };
        ColumnDesign id = design.AddColumn("Id");
        id.Type = TypeCatalog.For(typeof(int));
        id.Identity = true;
        id.IsPrimaryKey = true;
        design.Normalize();
        return design;
    }

    /// <summary>
    /// Reads a table's design.
    /// </summary>
    /// <param name="database">The database that holds the table.</param>
    /// <param name="tableName">The table's name.</param>
    /// <returns>The design, with <see cref="TableDesign.Original"/> set.</returns>
    /// <exception cref="InvalidOperationException">The table does not exist.</exception>
    /// <exception cref="NotSupportedException">A column has a type the designer cannot show.</exception>
    public static TableDesign Load(Database database, string tableName) => database.Read(() =>
    {
        DataTable table = database.Table(tableName);
        var design = new TableDesign { Name = table.TableName, Description = database.GetDescription(table.TableName) };
        HashSet<string> keyColumns = table.PrimaryKey.Select(c => c.ColumnName).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (DataColumn column in table.Columns)
        {
            SqlTypeInfo type = TypeCatalog.For(column.DataType);
            design.Columns.Add(new ColumnDesign
            {
                OriginalName = column.ColumnName,
                Name = column.ColumnName,
                Type = type,
                Length = type.HasLength ? column.MaxLength : ColumnDesign.DefaultLength,
                AllowNull = column.AllowDBNull,
                Identity = column.AutoIncrement,
                Seed = column.AutoIncrement ? column.AutoIncrementSeed : 1,
                Step = column.AutoIncrement ? column.AutoIncrementStep : 1,
                Default = column.AutoIncrement ? null : DefaultValueText.FromValue(column.DefaultValue),
                Description = database.GetDescription(table.TableName, column.ColumnName),
                IsPrimaryKey = keyColumns.Contains(column.ColumnName),
            });
        }

        foreach (Constraint constraint in table.Constraints)
        {
            if (constraint is UniqueConstraint unique)
            {
                if (unique.IsPrimaryKey)
                {
                    design.PrimaryKeyName = unique.ConstraintName;
                    continue;
                }

                var index = new IndexDesign { OriginalName = unique.ConstraintName, Name = unique.ConstraintName, IsUnique = true };
                index.Columns.AddRange(unique.Columns.Select(c => c.ColumnName));
                design.Indexes.Add(index);
            }
            else if (constraint is ForeignKeyConstraint foreign)
            {
                var key = new ForeignKeyDesign
                {
                    OriginalName = foreign.ConstraintName,
                    Name = foreign.ConstraintName,
                    ParentTable = foreign.RelatedTable.TableName,
                    DeleteRule = foreign.DeleteRule,
                    UpdateRule = foreign.UpdateRule,
                };
                key.Columns.AddRange(foreign.Columns.Select(c => c.ColumnName));
                key.ParentColumns.AddRange(foreign.RelatedColumns.Select(c => c.ColumnName));
                design.ForeignKeys.Add(key);
            }
        }

        foreach ((string name, string[] columns) in database.GetIndexes(tableName))
        {
            var index = new IndexDesign { OriginalName = name, Name = name };
            index.Columns.AddRange(columns);
            design.Indexes.Add(index);
        }

        design.MarkAsLoaded();
        return design;
    });
    #endregion
}
