using System.ComponentModel;
using Provident.Foundations.NetDb;
using Provident.Foundations.WinForms.Controls;

namespace NetDb.Management.Studio.Controls
{
    /// <summary>
    /// Displays and navigates the objects in the current database.
    /// </summary>
    public partial class ObjectExplorerControl : ProvidentControlBase
    {
        #region Public Events
        /// <summary>Occurs when a new query is requested.</summary>
        public event EventHandler? NewQueryRequested;
        /// <summary>Occurs when a new table is to be designed.</summary>
        public event EventHandler? CreateTableRequested;
        /// <summary>Occurs when rows from the selected table are requested.</summary>
        public event EventHandler? SelectRowsRequested;
        /// <summary>Occurs when the first 1000 rows of a table are requested.</summary>
        public event Events.TableEventHandler? SelectTopRowsRequested;
        /// <summary>Occurs when editing a table's rows is requested.</summary>
        public event Events.TableEventHandler? EditRowsRequested;
        /// <summary>Occurs when a table creation script is requested for an existing table.</summary>
        public event Events.TableEventHandler? ScriptTableRequested;
        /// <summary>Occurs when a table is to be opened in the table designer.</summary>
        public event Events.TableEventHandler? DesignTableRequested;
        /// <summary>Occurs when a refresh is requested.</summary>
        public event EventHandler? RefreshRequested;
        /// <summary>Occurs when the selected tree node changes.</summary>
        public event EventHandler? SelectionChanged;
        /// <summary>Occurs when the explorer is closed by the user.</summary>
        public event EventHandler? CloseRequested;
        #endregion

        #region Private Member Declarations
        private Database? _database;
        private readonly ToolStripMenuItem _selectRows;
        private readonly ToolStripMenuItem _newQuery;
        private readonly ToolStripMenuItem _createTable;
        private readonly ToolStripMenuItem _designTable;
        private readonly ToolStripMenuItem _refresh;
        private readonly TextBox _search;
        private TreeNode[] _unfilteredNodes = Array.Empty<TreeNode>();
        #endregion

        #region Constructor / Dispose Methods
        /// <summary>Initializes a new instance of the <see cref="ObjectExplorerControl"/> class.</summary>
        public ObjectExplorerControl() : base()
        {
            InitializeComponent();
            _search = new TextBox
            {
                Name = "ExplorerSearch",
                AccessibleName = "Search database objects",
                PlaceholderText = "Search objects...",
                Dock = DockStyle.Top
            };
            Panel searchPanel = new Panel { Dock = DockStyle.Top, Padding = new Padding(6), AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
            searchPanel.Controls.Add(_search);
            Controls.Add(searchPanel);
            Controls.SetChildIndex(searchPanel, 1);
            _search.TextChanged += HandleSearchChanged;
            DatabaseTreeControl.HideSelection = false;
            DatabaseTreeControl.HotTracking = true;
            components = new Container();
            ContextMenuStrip menu = new ContextMenuStrip(components);
            _newQuery = new ToolStripMenuItem("New Query", Properties.Resources.QueryView, HandleNewQueryClick);
            _createTable = new ToolStripMenuItem("New Table...", Properties.Resources.RowGroups, HandleCreateTableClick);
            _designTable = new ToolStripMenuItem("Design Table...", null, HandleDesignTableClick);
            _selectRows = new ToolStripMenuItem("Select Rows", null, HandleSelectRowsClick);
            _refresh = new ToolStripMenuItem("Refresh", Properties.Resources.Refresh, HandleRefreshClick);
            menu.Items.AddRange(new ToolStripItem[] { _newQuery, _createTable, _designTable, _selectRows, _refresh });
            menu.Opening += HandleMenuOpening;
            DatabaseTreeControl.ContextMenuStrip = menu;
            DatabaseTreeControl.NodeMouseClick += HandleNodeMouseClick;
            DatabaseTreeControl.NodeMouseDoubleClick += HandleNodeMouseDoubleClick;
            DatabaseTreeControl.AfterSelect += HandleSelectionChanged;
            DatabaseTreeControl.SelectTopRowsRequested += HandleSelectTopRowsRequested;
            DatabaseTreeControl.EditRowsRequested += HandleEditRowsRequested;
            DatabaseTreeControl.DesignTableRequested += HandleDesignTableRequested;
            DatabaseTreeControl.GenerateCreateTableSql += HandleScriptTableRequested;
            CloseButton.Click += HandleCloseClick;
        }
        #endregion

        #region Public Properties
        /// <summary>Gets the database tree displayed by the explorer.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public DatabaseTreeView DatabaseTree => DatabaseTreeControl;

        /// <summary>Gets the name of the selected table, if any.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string? SelectedTable => (DatabaseTreeControl.SelectedNode?.Tag as System.Data.DataTable)?.TableName;
        #endregion

        #region Public Methods / Functions
        /// <summary>Sets the database displayed by the explorer.</summary>
        /// <param name="database">The database to display, or null to clear the tree.</param>
        public void SetDatabase(Database? database)
        {
            if (ReferenceEquals(_database, database))
            {
                return;
            }

            _database = database;
            DatabaseTreeControl.Nodes.Clear();
            RefreshDatabaseTree();
        }

        /// <summary>Rebuilds the tree while preserving selection and expanded nodes where possible.</summary>
        public void RefreshDatabaseTree()
        {
            bool firstLoad = DatabaseTreeControl.Nodes.Count == 0;
            var expanded = new List<string[]>();
            foreach (TreeNode node in DatabaseTreeControl.Nodes)
            {
                SaveExpanded(node, expanded);
            }

            string[]? selected = DatabaseTreeControl.SelectedNode is TreeNode selectedNode ? GetPath(selectedNode) : null;
            HashSet<string> knownTables = CollectTableNames(_unfilteredNodes);

            DatabaseTreeControl.SetDbContent(_database);
            _unfilteredNodes = DatabaseTreeControl.Nodes.Cast<TreeNode>().ToArray();
            ApplySearch();

            DatabaseTreeControl.BeginUpdate();
            try
            {
                if (firstLoad)
                {
                    foreach (TreeNode root in DatabaseTreeControl.Nodes)
                    {
                        root.Expand();
                        foreach (TreeNode child in root.Nodes)
                        {
                            child.Expand();
                        }
                    }
                }
                else
                {
                    foreach (string[] path in expanded)
                    {
                        FindNode(path)?.Expand();
                    }

                    if (selected is not null && FindNode(selected) is TreeNode previous)
                    {
                        DatabaseTreeControl.SelectedNode = previous;
                    }
                }
            }
            finally
            {
                DatabaseTreeControl.EndUpdate();
            }

            if (!firstLoad && FindAddedTable(knownTables) is TreeNode added)
            {
                for (TreeNode? parent = added.Parent; parent is not null; parent = parent.Parent)
                {
                    parent.Expand();
                }

                DatabaseTreeControl.SelectedNode = added;
                added.EnsureVisible();
                DatabaseTreeControl.Focus();
            }
        }
        #endregion

        #region Private Event Handlers
        private void HandleSearchChanged(object? sender, EventArgs e) => ApplySearch();

        private void HandleNewQueryClick(object? sender, EventArgs e) => NewQueryRequested?.Invoke(this, EventArgs.Empty);

        private void HandleCreateTableClick(object? sender, EventArgs e) => CreateTableRequested?.Invoke(this, EventArgs.Empty);

        private void HandleSelectRowsClick(object? sender, EventArgs e) => SelectRowsRequested?.Invoke(this, EventArgs.Empty);

        private void HandleSelectTopRowsRequested(object? sender, Events.TableEventArgs e) => SelectTopRowsRequested?.Invoke(this, e);

        private void HandleEditRowsRequested(object? sender, Events.TableEventArgs e) => EditRowsRequested?.Invoke(this, e);

        private void HandleDesignTableRequested(object? sender, Events.TableEventArgs e) => DesignTableRequested?.Invoke(this, e);

        private void HandleDesignTableClick(object? sender, EventArgs e)
        {
            if (DatabaseTreeControl.SelectedNode?.Tag is System.Data.DataTable table)
            {
                DesignTableRequested?.Invoke(this, new Events.TableEventArgs(table));
            }
        }

        private void HandleScriptTableRequested(object? sender, Events.TableEventArgs e) => ScriptTableRequested?.Invoke(this, e);

        private void HandleRefreshClick(object? sender, EventArgs e) => RefreshRequested?.Invoke(this, EventArgs.Empty);

        private void HandleMenuOpening(object? sender, CancelEventArgs e) => UpdateMenu();

        private void HandleNodeMouseClick(object? sender, TreeNodeMouseClickEventArgs e) => DatabaseTreeControl.SelectedNode = e.Node;

        private void HandleNodeMouseDoubleClick(object? sender, TreeNodeMouseClickEventArgs e)
        {
            if (e.Button == MouseButtons.Left && e.Node?.Tag is System.Data.DataTable)
            {
                SelectRowsRequested?.Invoke(this, EventArgs.Empty);
            }
        }

        private void HandleSelectionChanged(object? sender, TreeViewEventArgs e) => SelectionChanged?.Invoke(this, EventArgs.Empty);

        private void HandleCloseClick(object? sender, EventArgs e) => CloseRequested?.Invoke(this, EventArgs.Empty);
        #endregion

        #region Private Methods / Functions
        private void ApplySearch()
        {
            string search = _search.Text.Trim();
            DatabaseTreeControl.BeginUpdate();
            try
            {
                DatabaseTreeControl.ClearTableSelection();
                DatabaseTreeControl.Nodes.Clear();
                foreach (TreeNode node in _unfilteredNodes)
                {
                    if (search.Length == 0)
                    {
                        DatabaseTreeControl.Nodes.Add(node);
                    }
                    else if (FilterNode(node, search) is TreeNode match)
                    {
                        DatabaseTreeControl.Nodes.Add(match);
                        match.ExpandAll();
                    }
                }
            }
            finally
            {
                DatabaseTreeControl.EndUpdate();
            }
        }

        private static TreeNode? FilterNode(TreeNode node, string search)
        {
            TreeNode copy = (TreeNode)node.Clone();
            copy.ContextMenuStrip = node.ContextMenuStrip;
            if (node.Text.Contains(search, StringComparison.CurrentCultureIgnoreCase))
            {
                return copy;
            }

            copy.Nodes.Clear();
            foreach (TreeNode child in node.Nodes)
            {
                if (FilterNode(child, search) is TreeNode match)
                {
                    copy.Nodes.Add(match);
                }
            }
            return copy.Nodes.Count > 0 ? copy : null;
        }

        private void UpdateMenu()
        {
            bool available = _database is not null && DatabaseTreeControl.Enabled;
            _newQuery.Enabled = available;
            _createTable.Enabled = available;
            _designTable.Enabled = available && SelectedTable is not null;
            _selectRows.Enabled = available && SelectedTable is not null;
            _refresh.Enabled = available;
        }

        private static string[] GetPath(TreeNode node)
        {
            var path = new List<string>();
            for (TreeNode? current = node; current is not null; current = current.Parent)
            {
                path.Add(current.Name);
            }

            path.Reverse();
            return path.ToArray();
        }

        private static void SaveExpanded(TreeNode node, List<string[]> paths)
        {
            if (node.IsExpanded)
            {
                paths.Add(GetPath(node));
            }

            foreach (TreeNode child in node.Nodes)
            {
                SaveExpanded(child, paths);
            }
        }

        private static HashSet<string> CollectTableNames(IEnumerable<TreeNode> nodes)
        {
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (TreeNode node in nodes)
            {
                if (node.Tag is System.Data.DataTable)
                {
                    names.Add(node.Name);
                }
                else
                {
                    names.UnionWith(CollectTableNames(node.Nodes.Cast<TreeNode>()));
                }
            }
            return names;
        }

        private TreeNode? FindAddedTable(HashSet<string> knownTables)
        {
            TreeNode? added = null;
            void Visit(IEnumerable<TreeNode> nodes)
            {
                foreach (TreeNode node in nodes)
                {
                    if (node.Tag is System.Data.DataTable)
                    {
                        if (!knownTables.Contains(node.Name))
                        {
                            added = node;
                        }
                    }
                    else
                    {
                        Visit(node.Nodes.Cast<TreeNode>());
                    }
                }
            }

            Visit(DatabaseTreeControl.Nodes.Cast<TreeNode>());
            return added;
        }

        private TreeNode? FindNode(string[] path)
        {
            TreeNodeCollection nodes = DatabaseTreeControl.Nodes;
            TreeNode? node = null;
            foreach (string name in path)
            {
                node = nodes.Cast<TreeNode>().FirstOrDefault(candidate => candidate.Name == name);
                if (node is null)
                {
                    return null;
                }

                nodes = node.Nodes;
            }
            return node;
        }
        #endregion
    }
}
