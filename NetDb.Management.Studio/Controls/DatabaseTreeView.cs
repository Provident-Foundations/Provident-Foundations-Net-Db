using NetDb.Management.Studio.Events;
using Provident.Foundations.Events.Arguments;
using Provident.Foundations.Events.Delegates;
using Provident.Foundations.NetDb;
using Provident.Foundations.WinForms.Controls;
using System.ComponentModel;
using System.Data;
using System.Text;

namespace NetDb.Management.Studio.Controls
{
    /// <summary>
    /// Defines a specialized TreeView control for displaying the object hierarchy in a database.
    /// </summary>
    /// <seealso cref="TreeView" />
    /// <seealso cref="AdaptiveTreeView" />
    public partial class DatabaseTreeView : ProvidentTreeView
    {
        #region Public Events        
        /// <summary>
        /// Occurs when updating the loading progress.
        /// </summary>
        public event ProgressUpdateEventHandler? ProgressUpdate;
        /// <summary>
        /// Occurs when a table-based generate insert stored procedure is requested.
        /// </summary>
        public event TableEventHandler? GenerateTableInsertStoredProcedure;
        /// <summary>
        /// Occurs when a table-based generate update stored procedure is requested.
        /// </summary>
        public event TableEventHandler? GenerateTableUpdateStoredProcedure;
        /// <summary>
        /// Occurs when a table-based generate delete stored procedure is requested.
        /// </summary>
        public event TableEventHandler? GenerateTableDeleteStoredProcedure;
        /// <summary>
        /// Occurs when a table-based generate get all records stored procedure is requested.
        /// </summary>
        public event TableEventHandler? GenerateTableGetAllStoredProcedure;
        /// <summary>
        /// Occurs when a table-based generate get records by id stored procedure is requested.
        /// </summary>
        public event TableEventHandler? GenerateTableGetByIdStoredProcedure;
        /// <summary>
        /// Occurs when a table-based generate all CRUD stored procedures is requested.
        /// </summary>
        public event TableEventHandler? GenerateTableAllStoredProcedures;
        /// <summary>
        /// Occurs when a table-based generate data definition class is requested.
        /// </summary>
        public event TableEventHandler? GenerateDataDefinition;
        /// <summary>
        /// Occurs when a table-based generate data access is requested.
        /// </summary>
        public event TableEventHandler? GenerateDataAccessClass;
        /// <summary>
        /// Occurs when a table-based generate all data classes is requested.
        /// </summary>
        public event TableEventHandler? GenerateClasses;
        /// <summary>
        /// Occurs when an edit table profile is requested.
        /// </summary>
        public event TableEventHandler? EditTableProfile;
        /// <summary>
        /// Occurs when the first 1000 rows of a table are requested.
        /// </summary>
        public event TableEventHandler? SelectTopRowsRequested;
        /// <summary>
        /// Occurs when editing a table's rows is requested.
        /// </summary>
        public event TableEventHandler? EditRowsRequested;
        /// <summary>
        /// Occurs when a table is to be opened in the table designer.
        /// </summary>
        public event TableEventHandler? DesignTableRequested;
        /// <summary>
        /// Occurs when a create table SQL generation is requested.
        /// </summary>
        public event TableEventHandler? GenerateCreateTableSql;
        #endregion

        #region Private Member Declarations

        #region Private Constants
        // Tree Node Objects Names
        private const string NodeNameDatabase = "Database";
        private const string NodeNameTablesFolder = "TablesFolder";
        private const string NodeNameColumnsFolder = "ColumnsFolder";
        private const string NodeNameColumn = "Column";
        private const string NodeTextTablesFolder = "Tables";
        private const string NodeTextColumnsFolder = "Columns";
        #endregion

        /// <summary>
        /// The currently selected / open database.
        /// </summary>
        private Database? _database;

        /// <summary>
        /// The currently selected table.
        /// </summary>
        private DataTable? _selectedTable;
        #endregion

        #region Constructor / Dispose Methods
        /// <summary>
        /// Initializes a new instance of the <see cref="DatabaseTreeView"/> class.
        /// </summary>
        /// <remarks>
        /// This is the default constructor.
        /// </remarks>
        public DatabaseTreeView() : base()
        {
            InitializeComponent();
            ImageList = ExplorerTreeImages.Create(components);
        }
        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (!IsDisposed && disposing)
            {
                components?.Dispose();
            }

            components = null;
            _database = null;
            _selectedTable = null;
            base.Dispose(disposing);
        }
        #endregion

        #region Public Properties        
        /// <summary>
        /// Gets the name of the currently selected database.
        /// </summary>
        /// <value>
        /// A string containing the name of the currently selected database.
        /// </value>
        [Browsable(false),
         DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string SelectedDatabase
        {
            get
            {
                if (SelectedNode == null)
                {
                    return string.Empty;
                }
                else
                {
                    string nodeText = SelectedNode.Text;
                    object? item = SelectedNode.Tag;
                    if (item is not null && nodeText == "Databases")
                    {
                        return "master";
                    }
                    else if (item is Database)
                    {
                        return _database.FileName;
                    }
                    else
                    {
                        TreeNode? ptr = SelectedNode;
                        do
                        {
                            ptr = ptr.Parent;
                        } while (ptr != null && !(ptr.Tag is Database));

                        if (ptr != null && ptr.Tag != null)
                        {
                            return ((Database)ptr.Tag).FileName!;
                        }
                        else
                        {
                            return "master";
                        }
                    }
                }
            }
        }
        #endregion

        internal void ClearTableSelection()
        {
            _selectedTable = null;
            SelectedNode = null;
        }

        #region Protected Method Overrides
        /// <summary>
        /// Raises the <see cref="TreeView.AfterSelect" /> event.
        /// </summary>
        /// <param name="e">A <see cref="TreeViewEventArgs" /> that contains the event data.</param>
        protected override void OnAfterSelect(TreeViewEventArgs e)
        {
            _selectedTable = e.Node?.Tag as DataTable;
            base.OnAfterSelect(e);
        }

        /// <inheritdoc/>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right && GetNodeAt(e.Location) is TreeNode node)
            {
                SelectedNode = node;
            }

            base.OnMouseDown(e);
        }
        #endregion

        #region Private Event Methods
        /// <summary>
        /// Raises the <see cref="ProgressUpdate" /> event.
        /// </summary>
        /// <param name="e">The <see cref="ProgressUpdateEventArgs"/> instance containing the event data.</param>
        private void OnProgressUpdate(ProgressUpdateEventArgs e)
        {
            ContinueInMainThread(() =>
            {
                ProgressUpdate?.Invoke(this, e);
            });
        }
        /// <summary>
        /// Raises the <see cref="GenerateTableInsertStoredProcedure" /> event.
        /// </summary>
        /// <param name="e">The <see cref="TableEventArgs"/> instance containing the event data.</param>
        private void OnGenerateTableInsertStoredProcedure(TableEventArgs e)
        {
            ContinueInMainThread(() =>
            {
                GenerateTableInsertStoredProcedure?.Invoke(this, e);
            });
        }
        /// <summary>
        /// Raises the <see cref="E:GenerateTableUpdateStoredProcedure" /> event.
        /// </summary>
        /// <param name="e">The <see cref="TableEventArgs"/> instance containing the event data.</param>
        private void OnGenerateTableUpdateStoredProcedure(TableEventArgs e)
        {
            ContinueInMainThread(() =>
            {
                GenerateTableUpdateStoredProcedure?.Invoke(this, e);
            });
        }
        /// <summary>
        /// Raises the <see cref="E:GenerateTableDeleteStoredProcedure" /> event.
        /// </summary>
        /// <param name="e">The <see cref="TableEventArgs"/> instance containing the event data.</param>
        private void OnGenerateTableDeleteStoredProcedure(TableEventArgs e)
        {
            ContinueInMainThread(() =>
            {
                GenerateTableDeleteStoredProcedure?.Invoke(this, e);
            });
        }
        /// <summary>
        /// Raises the <see cref="GenerateTableGetAllStoredProcedure" /> event.
        /// </summary>
        /// <param name="e">The <see cref="TableEventArgs"/> instance containing the event data.</param>
        private void OnGenerateTableGetAllStoredProcedure(TableEventArgs e)
        {
            ContinueInMainThread(() =>
            {
                GenerateTableGetAllStoredProcedure?.Invoke(this, e);
            });
        }
        /// <summary>
        /// Raises the <see cref="GenerateTableGetByIdStoredProcedure" /> event.
        /// </summary>
        /// <param name="e">The <see cref="TableEventArgs"/> instance containing the event data.</param>
        private void OnGenerateTableGetByIdStoredProcedure(TableEventArgs e)
        {
            ContinueInMainThread(() =>
            {
                GenerateTableGetByIdStoredProcedure?.Invoke(this, e);
            });
        }
        /// <summary>
        /// Raises the <see cref="E:GenerateTableAllStoredProcedures" /> event.
        /// </summary>
        /// <param name="e">The <see cref="TableEventArgs"/> instance containing the event data.</param>
        private void OnGenerateTableAllStoredProcedures(TableEventArgs e)
        {
            ContinueInMainThread(() =>
            {
                GenerateTableAllStoredProcedures?.Invoke(this, e);
            });
        }
        /// <summary>
        /// Raises the <see cref="E:GenerateDataDefinition" /> event.
        /// </summary>
        /// <param name="e">The <see cref="TableEventArgs"/> instance containing the event data.</param>
        private void OnGenerateDataDefinition(TableEventArgs e)
        {
            ContinueInMainThread(() =>
            {
                GenerateDataDefinition?.Invoke(this, e);
            });
        }
        /// <summary>
        /// Raises the <see cref="GenerateDataAccessClass" /> event.
        /// </summary>
        /// <param name="e">The <see cref="TableEventArgs"/> instance containing the event data.</param>
        private void OnGenerateDataAccessClass(TableEventArgs e)
        {
            ContinueInMainThread(() =>
            {
                GenerateDataAccessClass?.Invoke(this, e);
            });
        }
        /// <summary>
        /// Raises the <see cref="E:GenerateClasses" /> event.
        /// </summary>
        /// <param name="e">The <see cref="TableEventArgs"/> instance containing the event data.</param>
        private void OnGenerateClasses(TableEventArgs e)
        {
            ContinueInMainThread(() =>
            {
                GenerateClasses?.Invoke(this, e);
            });
        }
        /// <summary>
        /// Raises the <see cref="E:EditTableProfile" /> event.
        /// </summary>
        /// <param name="e">The <see cref="TableEventArgs"/> instance containing the event data.</param>
        private void OnEditTableProfile(TableEventArgs e)
        {
            ContinueInMainThread(() =>
            {
                EditTableProfile?.Invoke(this, e);
            });
        }
        /// <summary>
        /// Raises the <see cref="E:GenerateCreateTableSql" /> event.
        /// </summary>
        /// <param name="e">The <see cref="TableEventArgs"/> instance containing the event data.</param>
        private void OnGenerateCreateTableSql(TableEventArgs e)
        {
            ContinueInMainThread(() =>
            {
                GenerateCreateTableSql?.Invoke(this, e);
            });
        }
        #endregion

        #region Private Event Handlers
        #endregion

        #region Public Methods / Functions
        #endregion

        #region Protected Method Overrides
        /// <summary>
        /// Assigns the event handlers.
        /// </summary>
        protected override void AssignEventHandlers()
        {
            RemoveEventHandlers();
            TableMenu.Opening += HandleTableMenuOpening;
            TableMenuSelectTop1000.Click += HandleTableSelectTopRowsClick;
            TableMenuEditRows.Click += HandleTableEditRowsClick;
            TableMenuDesign.Click += HandleTableDesignClick;
            TableMenuScriptCreate.Click += HandleTableGenerateCreateTableClick;
        }
        /// <summary>
        /// Removes the event handlers.
        /// </summary>
        protected override void RemoveEventHandlers()
        {
            TableMenu.Opening -= HandleTableMenuOpening;
            TableMenuSelectTop1000.Click -= HandleTableSelectTopRowsClick;
            TableMenuEditRows.Click -= HandleTableEditRowsClick;
            TableMenuDesign.Click -= HandleTableDesignClick;
            TableMenuScriptCreate.Click -= HandleTableGenerateCreateTableClick;
        }
        /// <summary>
        /// Sets the state of the UI before performing a load operation.
        /// </summary>
        private void SetPreloadState()
        {
            Cursor = Cursors.WaitCursor;
            SuspendLayout();
            Enabled = false;
        }
        /// <summary>
        /// Sets the state of the UI after performing a load operation.
        /// </summary>
        private void SetPostloadState()
        {
            Enabled = true;
            ResumeLayout();
            Cursor = Cursors.Default;
        }
        #endregion

        #region Private Event Handlers		
        private void HandleTableMenuOpening(object? sender, CancelEventArgs e)
        {
            e.Cancel = !Enabled || _selectedTable is null;
        }

        private void HandleTableSelectTopRowsClick(object? sender, EventArgs e)
        {
            if (_selectedTable is DataTable table)
            {
                SelectTopRowsRequested?.Invoke(this, new TableEventArgs(table));
            }
        }

        private void HandleTableEditRowsClick(object? sender, EventArgs e)
        {
            if (_selectedTable is DataTable table)
            {
                EditRowsRequested?.Invoke(this, new TableEventArgs(table));
            }
        }

        private void HandleTableDesignClick(object? sender, EventArgs e)
        {
            if (_selectedTable is DataTable table)
            {
                DesignTableRequested?.Invoke(this, new TableEventArgs(table));
            }
        }

        /// <summary>
        /// Handles the event when the Table Menu-> Generate Insert SP menu item is clicked.
        /// </summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        private void HandleTableGenerateInsertClick(object? sender, EventArgs e)
        {
            if (_selectedTable != null)
            {
                OnGenerateTableInsertStoredProcedure(new TableEventArgs(_selectedTable));
            }
        }
        /// <summary>
        /// Handles the event when the Table Menu-> Generate Update SP menu item is clicked.
        /// </summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        private void HandleTableGenerateUpdateClick(object? sender, EventArgs e)
        {
            if (_selectedTable != null)
            {
                OnGenerateTableUpdateStoredProcedure(new TableEventArgs(_selectedTable));
            }
        }
        /// <summary>
        /// Handles the event when the Table Menu-> Generate Delete SP menu item is clicked.
        /// </summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        private void HandleTableGenerateDeleteClick(object? sender, EventArgs e)
        {
            if (_selectedTable != null)
            {
                OnGenerateTableDeleteStoredProcedure(new TableEventArgs(_selectedTable));
            }
        }
        /// <summary>
        /// Handles the event when the Table Menu-> Generate All stored procedures menu item is clicked.
        /// </summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        private void HandleTableGenerateGetAllClick(object? sender, EventArgs e)
        {
            if (_selectedTable != null)
            {
                OnGenerateTableGetAllStoredProcedure(new TableEventArgs(_selectedTable));
            }
        }
        /// <summary>
        /// Handles the event when the Table Menu-> Generate Get records by ID stored procedures menu item is clicked.
        /// </summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        private void HandleTableGenerateGetByIdClick(object? sender, EventArgs e)
        {
            if (_selectedTable != null)
            {
                OnGenerateTableGetByIdStoredProcedure(new TableEventArgs(_selectedTable));
            }
        }
        /// <summary>
        /// Handles the event when the Table Menu-> Generate all stored procedures menu item is clicked.
        /// </summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        private void HandleTableGenerateAllStoredProcsClick(object? sender, EventArgs e)
        {
            if (_selectedTable != null)
            {
                OnGenerateTableAllStoredProcedures(new TableEventArgs(_selectedTable));
            }
        }
        /// <summary>
        /// Handles the event when the Table Menu-> Generate all stored procedures menu item is clicked.
        /// </summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        private void HandleTableGenerateDataDefinitionClick(object? sender, EventArgs e)
        {
            if (_selectedTable != null)
            {
                OnGenerateDataDefinition(new TableEventArgs(_selectedTable));
            }
        }
        /// <summary>
        /// Handles the event when the Table Menu-> Generate Data Access Class menu item is clicked.
        /// </summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        private void HandleTableGenerateDataAccessClick(object? sender, EventArgs e)
        {
            if (_selectedTable != null)
            {
                OnGenerateDataAccessClass(new TableEventArgs(_selectedTable));
            }
        }
        /// <summary>
        /// Handles the event when the Table Menu-> Generate Classes menu item is clicked.
        /// </summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        private void HandleTableGenerateClassesClick(object? sender, EventArgs e)
        {
            if (_selectedTable != null)
            {
                OnGenerateClasses(new TableEventArgs(_selectedTable));
            }
        }
        /// <summary>
        /// Handles the event when the Table Menu-> Edit Profile menu item is clicked.
        /// </summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        private void HandleTableGenerateEditProfileClick(object? sender, EventArgs e)
        {
            if (_selectedTable != null)
            {
                OnEditTableProfile(new TableEventArgs(_selectedTable));
            }
        }
        /// <summary>
        /// Handles the event when the Table Menu-> Generate Create Table SQL menu item is clicked.
        /// </summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        private void HandleTableGenerateCreateTableClick(object? sender, EventArgs e)
        {
            if (_selectedTable != null)
            {
                OnGenerateCreateTableSql(new TableEventArgs(_selectedTable));
            }
        }
        #endregion

        #region Private Methods / Functions
        /// <summary>
        /// Updates the control with the content from the schema reference.
        /// </summary>
        public void SetDbContent(Database? database)
        {
            _database = database;
            _selectedTable = null;
            SetPreloadState();
            BeginUpdate();
            try
            {
                Nodes.Clear();
                if (database is null)
                {
                    return;
                }

                OnProgressUpdate(new ProgressUpdateEventArgs("Database", 0));
                TreeNode dbNode = new TreeNode
                {
                    ImageKey = ExplorerTreeImages.Database,
                    SelectedImageKey = ExplorerTreeImages.Database,
                    Name = NodeNameDatabase + database.Name,
                    Tag = database,
                    Text = database.Name,
                    ToolTipText = "The source NetDB database instance: " + database.Name
                };
                Nodes.Add(dbNode);

                TreeNode tablesFolderNode = new TreeNode
                {
                    ImageKey = ExplorerTreeImages.Folder,
                    SelectedImageKey = ExplorerTreeImages.Folder,
                    Name = NodeNameTablesFolder,
                    Text = NodeTextTablesFolder,
                    ToolTipText = NodeTextTablesFolder
                };
                dbNode.Nodes.Add(tablesFolderNode);

                database.Read(() =>
                {
                    foreach (string name in database.TableNames)
                    {
                        AddTableNode(tablesFolderNode, database.Table(name));
                    }
                });
            }
            finally
            {
                EndUpdate();
                SetPostloadState();
            }
        }
        /// <summary>
        /// Adds the tree node for the specified table.
        /// </summary>
        /// <param name="parentNode">
        /// The parent <see cref="TreeNode"/> instance.
        /// </param>
        /// <param name="table">
        /// The <see cref="SqlTable"/> instance being represented by the tree node.
        /// </param>
        private void AddTableNode(TreeNode parentNode, DataTable table)
        {
            // Create the table tree node.
            TreeNode tableNode = new TreeNode
            {
                SelectedImageKey = ExplorerTreeImages.Table,
                ImageKey = ExplorerTreeImages.Table,
                Name = table.TableName!,
                Tag = table,
                Text = table.TableName!,
                ToolTipText = table.TableName ?? string.Empty
            };
            tableNode.ContextMenuStrip = TableMenu;
            parentNode.Nodes.Add(tableNode);

            // Add the columns folder node for that table.
            TreeNode columnsNode = new TreeNode
            {
                ImageKey = ExplorerTreeImages.Folder,
                SelectedImageKey = ExplorerTreeImages.Folder,
                Name = table.TableName + NodeNameColumnsFolder,
                Tag = table.Columns,
                Text = NodeTextColumnsFolder,
                ToolTipText = NodeTextColumnsFolder
            };
            tableNode.Nodes.Add(columnsNode);

            // For each column,  add a column node.
            foreach (DataColumn col in table.Columns)
            {
                AddColumnNode(columnsNode, col);
            }
        }

        /// <summary>
        /// Adds the tree node for the specified column.
        /// </summary>
        /// <param name="parentNode">
        /// The parent <see cref="TreeNode"/> instance.
        /// </param>
        /// <param name="column">
        /// The <see cref="SqlColumn"/> instance being represented by the tree node.
        /// </param>
        private void AddColumnNode(TreeNode parentNode, DataColumn column)
        {
            // Create the SQL writer for the tool tip.
            StringBuilder builder = new StringBuilder();

            // Create the Code DOM instance for the column's data type.
            builder.Append(column.ColumnName);
            builder.Append(" " + column.DataType.Name);
            builder.Append(" " + (column.AllowDBNull ? "NULL" : "NOT NULL"));
            if (column.AutoIncrement)
            {
                builder.Append(" " + (column.AutoIncrementSeed != 0 ? "SEED=" + column.AutoIncrementSeed : ""));
            }

            // Generate the T-SQL for the tool tip value.
            string toolTip = builder.ToString();
            builder.Clear();

            // Create and add the column node.
            TreeNode columnNode = new TreeNode
            {
                SelectedImageKey = ExplorerTreeImages.Column,
                ImageKey = ExplorerTreeImages.Column,
                Name = column.ColumnName + NodeNameColumn,
                Tag = column,
                Text = column.ColumnName,
                ToolTipText = toolTip
            };
            parentNode.Nodes.Add(columnNode);

        }

        /// <summary>
        /// Creates the table event arguments instance for the currently selected table node.
        /// </summary>
        /// <returns>
        /// A <see cref="TableEventArgs"/> instance.
        /// </returns>
        private TableEventArgs CreateTableEventArguments()
        {
            TreeNode? selectedNode = SelectedNode;
            DataTable? table = null;

            if (selectedNode != null && selectedNode.Tag != null)
            {
                table = (selectedNode.Tag as DataTable);
            }

            return new TableEventArgs(table);
        }
        #endregion
    }
}
