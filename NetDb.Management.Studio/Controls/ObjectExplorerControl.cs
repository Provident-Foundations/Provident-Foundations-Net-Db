using Provident.Foundations.NetDb;
using Provident.Foundations.WinForms.Controls;
using System.Data;

namespace NetDb.Management.Studio.Controls
{
    public partial class ObjectExplorerControl : ProvidentControlBase
    {
        private Database? _database;

        public ObjectExplorerControl() : base()
        {
            InitializeComponent();
        }

        public DatabaseTreeView DatabaseTree => DatabaseTreeControl;

        public void SetDatabase(Database? database)
        {
            if (ReferenceEquals(_database, database))
            {
                return;
            }

            _database = database;
            DatabaseTree.Nodes.Clear();
            RefreshDatabaseTree();
        }

        public void RefreshDatabaseTree()
        {
            if (_database is null)
            {
                DatabaseTree.Nodes.Clear();
                return;
            }

            Database database = _database;
            TreeNode root = database.Read(() =>
            {
                var node = new TreeNode(database.FileName is null ? "In-memory database" : Path.GetFileName(database.FileName))
                {
                    Tag = database
                };
                TreeNode tables = node.Nodes.Add("Tables");
                foreach (string name in database.TableNames)
                {
                    DataTable table = database.Table(name);
                    TreeNode tableNode = tables.Nodes.Add(name);
                    tableNode.Tag = name;
                    TreeNode columns = tableNode.Nodes.Add("Columns");
                    foreach (DataColumn column in table.Columns)
                    {
                        string key = table.PrimaryKey.Contains(column) ? " [PK]" : "";
                        columns.Nodes.Add($"{column.ColumnName} ({column.DataType.Name}{(column.AllowDBNull ? ", nullable" : ", not null")}){key}");
                    }

                    TreeNode constraints = tableNode.Nodes.Add("Constraints");
                    foreach (Constraint constraint in table.Constraints)
                    {
                        string description = constraint switch
                        {
                            UniqueConstraint unique => $"{(unique.IsPrimaryKey ? "Primary key" : "Unique")} ({string.Join(", ", unique.Columns.Select(column => column.ColumnName))})",
                            ForeignKeyConstraint foreign => $"Foreign key -> {foreign.RelatedTable.TableName}",
                            _ => constraint.GetType().Name
                        };
                        constraints.Nodes.Add($"{constraint.ConstraintName}: {description}");
                    }

                    TreeNode indexes = tableNode.Nodes.Add("Indexes");
                    foreach (var index in database.GetIndexes(name))
                    {
                        indexes.Nodes.Add($"{index.Name} ({string.Join(", ", index.Columns)})");
                    }
                }
                return node;
            });

            DatabaseTree.BeginUpdate();
            try
            {
                DatabaseTree.Nodes.Clear();
                DatabaseTree.Nodes.Add(root);
                root.Expand();
                root.Nodes[0].Expand();
            }
            finally
            {
                DatabaseTree.EndUpdate();
            }
        }
    }
}
