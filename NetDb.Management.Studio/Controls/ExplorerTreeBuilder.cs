using System.Data;
using Provident.Foundations.NetDb;

namespace NetDb.Management.Studio.Controls;

internal static class ExplorerTreeBuilder
{
    public static TreeNode Build(Database database) => database.Read(() =>
    {
        var root = new TreeNode(database.FileName is null ? "In-memory database" : Path.GetFileName(database.FileName))
        {
            Name = "database",
            Tag = database
        };
        TreeNode tables = root.Nodes.Add("tables", "Tables");
        foreach (string name in database.TableNames)
        {
            DataTable table = database.Table(name);
            TreeNode tableNode = tables.Nodes.Add(name, name);
            tableNode.Tag = name;
            TreeNode columns = tableNode.Nodes.Add("columns", "Columns");
            foreach (DataColumn column in table.Columns)
            {
                string key = table.PrimaryKey.Contains(column) ? " [PK]" : "";
                columns.Nodes.Add(column.ColumnName, $"{column.ColumnName} ({column.DataType.Name}{(column.AllowDBNull ? ", nullable" : ", not null")}){key}");
            }

            TreeNode constraints = tableNode.Nodes.Add("constraints", "Constraints");
            foreach (Constraint constraint in table.Constraints)
            {
                string description = constraint switch
                {
                    UniqueConstraint unique => $"{(unique.IsPrimaryKey ? "Primary key" : "Unique")} ({string.Join(", ", unique.Columns.Select(column => column.ColumnName))})",
                    ForeignKeyConstraint foreign => $"Foreign key -> {foreign.RelatedTable.TableName}",
                    _ => constraint.GetType().Name
                };
                constraints.Nodes.Add(constraint.ConstraintName, $"{constraint.ConstraintName}: {description}");
            }

            TreeNode indexes = tableNode.Nodes.Add("indexes", "Indexes");
            foreach (var index in database.GetIndexes(name))
            {
                indexes.Nodes.Add(index.Name, $"{index.Name} ({string.Join(", ", index.Columns)})");
            }
        }
        return root;
    });
}
