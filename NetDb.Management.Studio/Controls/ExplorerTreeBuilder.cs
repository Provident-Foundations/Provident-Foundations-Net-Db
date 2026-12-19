using System.Data;
using Provident.Foundations.NetDb;

namespace NetDb.Management.Studio.Controls;

/// <summary>
/// Builds the Object Explorer tree from the database schema.
/// </summary>
internal static class ExplorerTreeBuilder
{
    #region Public Methods / Functions
    /// <summary>
    /// Builds the database, table, column, constraint, and index nodes.
    /// </summary>
    /// <param name="database">The database whose schema is displayed.</param>
    /// <returns>The root node of the database tree.</returns>
    public static TreeNode Build(Database database) => database.Read(() =>
    {
        var root = new TreeNode(database.FileName is null ? "In-memory database" : Path.GetFileName(database.FileName))
        {
            Name = "database",
            Tag = database,
            ImageKey = ExplorerTreeImages.Database,
            SelectedImageKey = ExplorerTreeImages.Database
        };
        TreeNode tables = root.Nodes.Add("tables", "Tables", ExplorerTreeImages.Folder, ExplorerTreeImages.Folder);
        foreach (string name in database.TableNames)
        {
            DataTable table = database.Table(name);
            TreeNode tableNode = tables.Nodes.Add(name, name, ExplorerTreeImages.Table, ExplorerTreeImages.Table);
            tableNode.Tag = name;
            TreeNode columns = tableNode.Nodes.Add("columns", "Columns", ExplorerTreeImages.Folder, ExplorerTreeImages.Folder);
            foreach (DataColumn column in table.Columns)
            {
                string key = table.PrimaryKey.Contains(column) ? " [PK]" : "";
                columns.Nodes.Add(column.ColumnName, $"{column.ColumnName} ({column.DataType.Name}{(column.AllowDBNull ? ", nullable" : ", not null")}){key}",
                    ExplorerTreeImages.Column, ExplorerTreeImages.Column);
            }

            TreeNode constraints = tableNode.Nodes.Add("constraints", "Constraints", ExplorerTreeImages.Folder, ExplorerTreeImages.Folder);
            foreach (Constraint constraint in table.Constraints)
            {
                string description = constraint switch
                {
                    UniqueConstraint unique => $"{(unique.IsPrimaryKey ? "Primary key" : "Unique")} ({string.Join(", ", unique.Columns.Select(column => column.ColumnName))})",
                    ForeignKeyConstraint foreign => $"Foreign key -> {foreign.RelatedTable.TableName}",
                    _ => constraint.GetType().Name
                };
                constraints.Nodes.Add(constraint.ConstraintName, $"{constraint.ConstraintName}: {description}",
                    ExplorerTreeImages.Constraint, ExplorerTreeImages.Constraint);
            }

            TreeNode indexes = tableNode.Nodes.Add("indexes", "Indexes", ExplorerTreeImages.Folder, ExplorerTreeImages.Folder);
            foreach ((string Name, string[] Columns) index in database.GetIndexes(name))
            {
                indexes.Nodes.Add(index.Name, $"{index.Name} ({string.Join(", ", index.Columns)})",
                    ExplorerTreeImages.Index, ExplorerTreeImages.Index);
            }
        }
        return root;
    });
    #endregion
}
