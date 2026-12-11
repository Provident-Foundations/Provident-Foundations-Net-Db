using System.ComponentModel;
using Provident.Foundations.NetDb;
using Provident.Foundations.WinForms.Controls;

namespace NetDb.Management.Studio.Controls
{
    public partial class ObjectExplorerControl : ProvidentControlBase
    {
        private Database? _database;
        private readonly ToolStripMenuItem _selectRows;
        private readonly ToolStripMenuItem _newQuery;
        private readonly ToolStripMenuItem _createTable;
        private readonly ToolStripMenuItem _refresh;

        public ObjectExplorerControl() : base()
        {
            InitializeComponent();
            components = new Container();
            var menu = new ContextMenuStrip(components);
            _newQuery = new ToolStripMenuItem("New Query", Properties.Resources.QueryView, (_, _) => NewQueryRequested?.Invoke(this, EventArgs.Empty));
            _createTable = new ToolStripMenuItem("New Table Script", Properties.Resources.RowGroups, (_, _) => CreateTableRequested?.Invoke(this, EventArgs.Empty));
            _selectRows = new ToolStripMenuItem("Select Rows", null, (_, _) => SelectRowsRequested?.Invoke(this, EventArgs.Empty));
            _refresh = new ToolStripMenuItem("Refresh", Properties.Resources.Refresh, (_, _) => RefreshRequested?.Invoke(this, EventArgs.Empty));
            menu.Items.AddRange(new ToolStripItem[] { _newQuery, _createTable, _selectRows, _refresh });
            menu.Opening += (_, _) => UpdateMenu();
            DatabaseTreeControl.ContextMenuStrip = menu;
            DatabaseTreeControl.NodeMouseClick += (_, e) => DatabaseTreeControl.SelectedNode = e.Node;
            DatabaseTreeControl.NodeMouseDoubleClick += (_, e) =>
            {
                if (e.Button == MouseButtons.Left && e.Node.Tag is string)
                    SelectRowsRequested?.Invoke(this, EventArgs.Empty);
            };
            DatabaseTreeControl.AfterSelect += (_, _) => SelectionChanged?.Invoke(this, EventArgs.Empty);
            CloseButton.Click += (_, _) => CloseRequested?.Invoke(this, EventArgs.Empty);
        }

        public event EventHandler? NewQueryRequested;
        public event EventHandler? CreateTableRequested;
        public event EventHandler? SelectRowsRequested;
        public event EventHandler? RefreshRequested;
        public event EventHandler? SelectionChanged;
        public event EventHandler? CloseRequested;

        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public DatabaseTreeView DatabaseTree => DatabaseTreeControl;

        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string? SelectedTable => DatabaseTreeControl.SelectedNode?.Tag as string;

        public void SetDatabase(Database? database)
        {
            if (ReferenceEquals(_database, database))
                return;

            _database = database;
            DatabaseTreeControl.Nodes.Clear();
            RefreshDatabaseTree();
        }

        public void RefreshDatabaseTree()
        {
            if (_database is null)
            {
                DatabaseTreeControl.Nodes.Clear();
                return;
            }

            var expanded = new List<string[]>();
            foreach (TreeNode node in DatabaseTreeControl.Nodes)
                SaveExpanded(node, expanded);
            string[]? selected = DatabaseTreeControl.SelectedNode is TreeNode selectedNode ? GetPath(selectedNode) : null;
            bool firstLoad = DatabaseTreeControl.Nodes.Count == 0;
            TreeNode root = ExplorerTreeBuilder.Build(_database);
            DatabaseTreeControl.BeginUpdate();
            try
            {
                DatabaseTreeControl.Nodes.Clear();
                DatabaseTreeControl.Nodes.Add(root);
                if (firstLoad)
                {
                    root.Expand();
                    root.Nodes[0].Expand();
                }
                else
                {
                    foreach (string[] path in expanded)
                        FindNode(path)?.Expand();
                }
                if (selected is not null)
                    DatabaseTreeControl.SelectedNode = FindNode(selected);
            }
            finally
            {
                DatabaseTreeControl.EndUpdate();
            }
        }

        private void UpdateMenu()
        {
            bool available = _database is not null && DatabaseTreeControl.Enabled;
            _newQuery.Enabled = available;
            _createTable.Enabled = available;
            _selectRows.Enabled = available && SelectedTable is not null;
            _refresh.Enabled = available;
        }

        private static string[] GetPath(TreeNode node)
        {
            var path = new List<string>();
            for (TreeNode? current = node; current is not null; current = current.Parent)
                path.Add(current.Name);
            path.Reverse();
            return path.ToArray();
        }

        private static void SaveExpanded(TreeNode node, List<string[]> paths)
        {
            if (node.IsExpanded)
                paths.Add(GetPath(node));
            foreach (TreeNode child in node.Nodes)
                SaveExpanded(child, paths);
        }

        private TreeNode? FindNode(string[] path)
        {
            TreeNodeCollection nodes = DatabaseTreeControl.Nodes;
            TreeNode? node = null;
            foreach (string name in path)
            {
                node = nodes.Cast<TreeNode>().FirstOrDefault(candidate => candidate.Name == name);
                if (node is null)
                    return null;
                nodes = node.Nodes;
            }
            return node;
        }
    }
}
