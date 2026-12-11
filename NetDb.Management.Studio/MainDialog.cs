using Provident.Foundations.NetDb;
using Provident.Foundations.WinForm.Dialogs;
using System.Data;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.Window;

namespace NetDb.Management.Studio;

/// <summary>
/// Hosts the database explorer and query documents for a single NetDb database.
/// </summary>
public partial class MainDialog : ProvidentDialogBase
{
    #region Private Member Declarations
    /// <summary>
    /// The reference to the database instance.
    /// </summary>
    private Database? _database;

    /// <summary>
    /// Diagnostic timer.
    /// </summary>
    private System.Windows.Forms.Timer? _diagnosticTimer;

    /// <summary>
    /// The currently executing/busy flag.
    /// </summary>
    private bool _executing;

    /// <summary>
    /// The query number value.
    /// </summary>
    private int _queryNumber;
    #endregion

    #region Constructor / Dispose Methods
    /// <summary>
    /// Initializes the management studio window.
    /// </summary>
    public MainDialog()
    {
        InitializeComponent();
        UpdateWorkspace();
    }
    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (!IsDisposed && disposing)
        {
            _diagnosticTimer?.Dispose();
            _database?.Dispose();
            components?.Dispose();
        }

        _diagnosticTimer = null;
        _database = null;
        components = null;
        base.Dispose(disposing);
    }
    #endregion

    #region Protected Method Overrides
    /// <summary>
    /// Creates the event handlers for the dialog. This method is called after the dialog has been constructed and is 
    /// used to set up any necessary event subscriptions.
    /// </summary>
    protected override void AssignEventHandlers()
    {
        // File Menu
        FileMenuCreateNewDb.Click += HandleFileMenuCreateDbClicked;
        FileMenuOpenDb.Click += HandleFileMenuOpenDbClicked;
        FileMenuCloseDb.Click += HandleFileMenuCloseDbClicked;

        FileMenuExit.Click += HandleFileMenuExitClicked;
        
        // Db Tree Context Menu
        DbTreeMenu.Opening += HandleGenericControlChange;
        DbTree.NodeMouseClick += HandleDbTreeNodeMouseClick;
        DbTree.NodeMouseDoubleClick += HandleDbTreeDoubleClick;

    }

    /// <summary>
    /// Removes the event handlers for the dialog. This method is called when the dialog is being disposed and is used 
    /// to clean up any event subscriptions.
    /// </summary>
    protected override void RemoveEventHandlers()
    {
        // File Menu
        FileMenuCreateNewDb.Click -= HandleFileMenuCreateDbClicked;
        FileMenuOpenDb.Click -= HandleFileMenuOpenDbClicked;
        FileMenuCloseDb.Click -= HandleFileMenuCloseDbClicked;

        FileMenuExit.Click -= HandleFileMenuExitClicked;

        // Db Tree Context Menu
        DbTreeMenu.Opening -= HandleGenericControlChange;
        DbTree.NodeMouseClick -= HandleDbTreeNodeMouseClick;
        DbTree.NodeMouseDoubleClick -= HandleDbTreeDoubleClick;

        // Timer
        if (_diagnosticTimer is not null)
        {
            _diagnosticTimer.Tick += HandleDiagnosticsTimerClick;
        }
    }

    /// <summary>
    /// Initializes the data content for the dialog. This method is called after the dialog has been constructed and is used 
    /// to set up any necessary data bindings or initial state.
    /// </summary>
    protected override void InitializeDataContent()
    {
        CreateDiagnosticsTimer();
    }
    /// <summary>
    /// Sets the display state for the dialog. This method is called to update the enabled/disabled state of controls based on the current state of the database and execution status.
    /// </summary>
    protected override void SetDisplayState()
    {
        bool databaseIsOpen = _database is not null;
        bool canDoDbOperations = databaseIsOpen && !_executing;

        // Tree View Context Menu
        DbMenuNewQuery.Enabled = canDoDbOperations;
        DbMenuCreateTableScript.Enabled = canDoDbOperations;
        DbMenuSelectRows.Enabled = databaseIsOpen && !_executing && DbTree.SelectedNode?.Tag is string;
        DbMenuRefresh.Enabled = canDoDbOperations;

        // Main Tool bar
        foreach (ToolStripItem item in this.toolStrip1.Items)
        {
            item.Enabled = canDoDbOperations;
        }

        // Form Title
        Text = !databaseIsOpen ? 
                "NetDB Management Studio" :
                $"NetDb Management Studio - {_database.FileName ?? "In-memory database"}";

        // Status Label.
        MainStatus.Text = !databaseIsOpen ? 
            "Ready - No database open" : _executing ? "Executing query..." :
            $"Connected: {_database.FileName ?? "in-memory"}";

        // Explorer
        DbTree.Enabled = !_executing;
        if (_database is null)
        {
            DbTree.Nodes.Clear();
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (_executing)
        {
            e.Cancel = true;
            MessageBox.Show(this, "Wait for the current query to finish before closing.", Text,
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        else
        {
            if (!CloseDocuments())
            {
                e.Cancel = true;
            }
            else
            {
                ReleaseDatabase();
            }
        }
        base.OnFormClosing(e);
    }

    /// <summary>
    /// Sets the state of the dialog when it is busy.
    /// </summary>
    protected override void SetPreLoadState()
    {
        Cursor = Cursors.WaitCursor;
        MainMenu.Enabled = false;
        toolStrip1.Enabled = false;
        ExplorerPanel.Enabled = false;
        ExplorerSplitter.Enabled = false;
        Application.DoEvents();
        SuspendLayout();
    }

    /// <summary>
    /// Sets the state of the dialog when the dialog is idle.
    /// </summary>
    protected override void SetPostLoadState()
    {
        Cursor = Cursors.Default;
        MainMenu.Enabled = true;
        toolStrip1.Enabled = true;
        ExplorerPanel.Enabled = true;
        ExplorerSplitter.Enabled = true;
        ResumeLayout();
    }
    #endregion

    #region Private Event Handlers
    /// <summary>
    /// Handles the event when the File -> Create New menu item is clicked.
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private void HandleFileMenuCreateDbClicked(object? sender, EventArgs e) 
    {
        SetPreLoadState();
        
        NewDatabase();

        SetDisplayState();
        SetPostLoadState();
            
    }
    private void HandleFileMenuOpenDbClicked(object? sender, EventArgs e)
    {
        SetPreLoadState();

        ChooseDatabase();

        SetDisplayState();
        SetPostLoadState();
    }
    private void HandleFileMenuCloseDbClicked(object? sender, EventArgs e)
    {
        SetPreLoadState();

        CloseDatabase();

        SetDisplayState();
        SetPostLoadState();
    }

    private void HandleFileMenuExitClicked(object? sender, EventArgs e)
    {
        SetPreLoadState();
        CloseDocuments();
        CloseDatabase();
        SetPreLoadState();
        Close();
    }
    /// <summary>
    /// Handles the event when a node in the DB tree is clicked.
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private void HandleDbTreeNodeMouseClick(object? sender, TreeNodeMouseClickEventArgs e)
    {
        DbTree.SelectedNode = e.Node;
        SetDisplayState();
    }

    /// <summary>
    /// Handles the event when a node in the DB tree is double-clicked.
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private void HandleDbTreeDoubleClick(object? sender, EventArgs e)
    {
        SelectTable();
        SetDisplayState();
    }

    /// <summary>
    /// Handles the event when the diagnostic timer interval occurs.
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private void HandleDiagnosticsTimerClick(object? sender, EventArgs e)
    {
        if (!_executing && _database?.LastCheckpointException is not null)
        {
            MainStatusLabel.Text = "Checkpoint failure recorded - see Database > Last Checkpoint Error.";
        }
    }
    #endregion

    #region Private Methods / Functions
    /// <summary>
    /// Creates the diagnostics timer used on the dialog.
    /// </summary>
    private void CreateDiagnosticsTimer()
    {
        _diagnosticTimer = new System.Windows.Forms.Timer(components!) { Interval = 2000, Enabled = true };
        _diagnosticTimer.Tick += HandleDiagnosticsTimerClick;
    }

    private void NewDatabase()
    {
        bool canContinue = true;

        if (_database is not null)
        {
            canContinue = GetUserConfirmation(
                "Close Existing Database?",
                "A database is already open.  Do you want to checkpoint and close the database?");
            SetPreLoadState();
        }
        if (canContinue)
        {
            string? fileName = ShowNewDatabaseDialog();
            if (fileName is not null)
            {
                if (File.Exists(fileName))
                {
                    ShowError("NetDB Management Studio", "The database file you specified already exists. Open it instead, or choose another name.");
                }
                else if (File.Exists(fileName + ".log"))
                {
                    ShowError("NetDB Management Studio", "The database file you specified cannot be used because a log file already exists. Choose another name for your database.");
                }
                else
                {
                    if (_database is not null)
                    {
                        _database.Checkpoint();
                        _database.Dispose();
                        _database = null;
                    }
                    OpenDatabase(fileName, create: true);
                }
            }
        }
    }

    private string? ShowNewDatabaseDialog()
    {
        string? fileName = null;

        SaveFileDialog dialog = new SaveFileDialog
        {
            Title = "Create NetDB database",
            Filter = "NetDB databases (*.netdb)|*.netdb|All files (*.*)|*.*",
            DefaultExt = "netdb",
            AddExtension = true,
            OverwritePrompt = false,
            AddToRecent = true,
            AutoUpgradeEnabled = true,
            SupportMultiDottedExtensions = true
        };

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            fileName = dialog.FileName;
        }

        dialog.Dispose();
        return fileName;
    }
    private string? ShowOpenDatabaseDialog()
    {
        string? fileName = null;

        OpenFileDialog dialog = new OpenFileDialog
        {
            Title = "Open NetDB database",
            Filter = "NetDB databases (*.netdb)|*.netdb|All files (*.*)|*.*",
            DefaultExt = "netdb",
            AddExtension = true,
            AddToRecent = true,
            AutoUpgradeEnabled = true,
            SupportMultiDottedExtensions = true,
            CheckFileExists = true,
            CheckPathExists = true,
            Multiselect = false
        };

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            fileName = dialog.FileName;
        }

        dialog.Dispose();

        return fileName;
    }
    private void ChooseDatabase()
    {
        bool canContinue = true;
        SetPreLoadState();

        if (_database is not null)
        {
            canContinue = GetUserConfirmation("Close Existing Database?", "A database is already open.  Do you want to checkpoint and close the database?");
            SetPreLoadState();
        }
        if (canContinue)
        {
            string? fileName = ShowOpenDatabaseDialog();
            if (fileName is not null)
            {
                if (!File.Exists(fileName))
                {
                    ShowError("NetDB Management Studio", "The database file you specified does not exist.");
                }
                else
                {
                    if (_database is not null)
                    {
                        _database.Checkpoint();
                        _database.Dispose();
                        _database = null;
                    }
                    OpenDatabase(fileName);
                }
            }
        }
        SetDisplayState();
        SetPostLoadState();
    }

    private void OpenDatabase(string? path, bool create = false)
    {
        if (_executing)
        {
            return;
        }
        if (path is not null && _database?.FileName is string current &&
            string.Equals(Path.GetFullPath(path), current, StringComparison.OrdinalIgnoreCase))
        {
            MainStatus.Text = "This database is already open.";
            return;
        }
        if (!CloseDocuments())
        {
            return;
        }
        if (!ReleaseDatabase())
        {
            UpdateWorkspace();
            return;
        }

        Database? opened = null;
        try
        {
            opened = path is null ? new Database() : new Database(path);
            if (create)
            {
                opened.Checkpoint();
            }
            _database = opened;
            opened = null;
            UpdateWorkspace();
            RefreshExplorer();
            if (_database.DiscardedLogTailBytes > 0)
            {
                MessageBox.Show(this, $"Recovery removed {_database.DiscardedLogTailBytes} incomplete log bytes. " +
                    "A damaged record length can also appear incomplete. Review the database before continuing.",
                    "Recovery notice", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        catch (Exception ex)
        {
            ShowError("NetDB Management Studio", $"Could not open the database.\n\n{ex.Message}");
            UpdateWorkspace();
        }
        finally
        {
            if (opened is not null)
            {
                try { opened.Dispose(); }
                catch (Exception ex) { ShowError(
                    "NetDB Management Studio", 
                    $"Could not close the database after opening failed.\n\n{ex.Message}"); }
            }
        }
    }

    private void CloseDatabase()
    {
        if (_executing || !CloseDocuments())
        {
            return;
        }
        ReleaseDatabase();
        UpdateWorkspace();
    }

    private bool ReleaseDatabase()
    {
        bool success = false;

        Database? dbClosing = _database;
        _database = null;
        if (dbClosing is not null)
        {
            try
            {
                dbClosing.Checkpoint();
                dbClosing.Dispose();
                success = true;
            }
            catch (Exception ex)
            {
                ShowError(
                    "NetDB Management Studio",
                    $"The database closed, but its final checkpoint failed. Reopen it to recover the log.\n\n{ex.Message}");
                success = false;
            }
        }
        return success;
    }

    private bool CloseDocuments()
    {
        foreach (Form child in MdiChildren)
        {
            child.Close();
            if (!child.IsDisposed)
            {
                return false;
            }
        }
        return true;
    }

    private void UpdateWorkspace()
    {
    }

    private void RefreshExplorer()
    {
        if (_database is not null && _executing)
        {
            try
            {
                TreeNode root = _database.Read(() =>
                {
                    var node = new TreeNode(_database.FileName is null ? "In-memory database" : Path.GetFileName(_database.FileName));
                    TreeNode tables = node.Nodes.Add("Tables");
                    foreach (string name in _database.TableNames)
                    {
                        DataTable table = _database.Table(name);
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
                        foreach (var index in _database.GetIndexes(name))
                        {
                            indexes.Nodes.Add($"{index.Name} ({string.Join(", ", index.Columns)})");
                        }
                    }
                    return node;
                });
                DbTree.BeginUpdate();
                try
                {
                    DbTree.BeginUpdate();
                    DbTree.Nodes.Clear();
                    DbTree.Nodes.Add(root);
                    root.Expand();
                    root.Nodes[0].Expand();
                }
                finally
                {
                    DbTree.EndUpdate();
                }
            }
            catch (Exception ex)
            {
                ShowError(
                    "NetDB Management Studio",
                    $"Could not refresh Object Explorer.\n\n{ex.Message}");
            }
        }
    }

    private void NewQuery(string? sql = null, string? fileName = null)
    {
        if (_database is null || _executing)
        {
            return;
        }
        var query = new QueryDocument(++_queryNumber, sql, fileName) { MdiParent = this };
        query.ExecuteRequested += (_, _) => ExecuteQuery(query);
        query.Show();
    }

    private QueryDocument? ActiveQuery() => ActiveMdiChild as QueryDocument;

    private void OpenSqlFile()
    {
        using var dialog = new OpenFileDialog { Filter = "SQL files (*.sql)|*.sql|All files (*.*)|*.*" };
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }
        try { NewQuery(File.ReadAllText(dialog.FileName), dialog.FileName); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ShowError(
                "NetDB Management Studio",
                $"Could not open the SQL file.\n\n{ex.Message}");
        }
    }

    private void CreateTableScript() => NewQuery("CREATE TABLE [NewTable] (\r\n    [Id] INT PRIMARY KEY\r\n);");

    private void SelectTable()
    {
        if (DbTree.SelectedNode?.Tag is string name)
        {
            NewQuery($"SELECT * FROM [{name.Replace("]", "]]")}];");
        }
    }

    private void ExecuteActiveQuery()
    {
        if (ActiveQuery() is QueryDocument query)
        {
            ExecuteQuery(query);
        }
    }

    private void ExecuteQuery(QueryDocument query)
    {
        if (_database is null || _executing)
        {
            return;
        }
        string sql = query.SelectedSql;
        if (string.IsNullOrWhiteSpace(sql))
        {
            ShowError("NetDB Management Studio", "Enter or select a SQL statement to execute.");
            return;
        }
        _executing = true;
        query.SetExecuting(true);
        UpdateWorkspace();
        Database target = _database;
        Exception? previousCheckpointFailure = target.LastCheckpointException;
        _ = Task.Run(() =>
        {
            QueryResult? result = null;
            Exception? error = null;
            try
            {
                result = QueryRunner.Run(target, sql);
            }
            catch (Exception ex)
            {
                error = ex;
            }
            BeginInvoke(() => CompleteQuery(query, target, previousCheckpointFailure, result, error));
        });
    }

    private void CompleteQuery(QueryDocument query, Database target, Exception? previousCheckpointFailure,
        QueryResult? result, Exception? error)
    {
        try
        {
            if (error is not null)
            {
                query.ShowFailure(error);
            }
            else if (result is not null)
            {
                query.ShowResult(result);
                if (target.LastCheckpointException is Exception failure && !ReferenceEquals(previousCheckpointFailure, failure))
                {
                    query.ShowCheckpointWarning(failure);
                }
            }
        }
        finally
        {
            _executing = false;
            query.SetExecuting(false);
            UpdateWorkspace();
            RefreshExplorer();
        }
    }

    private void Checkpoint()
    {
        if (_database?.FileName is null)
        {
            ShowError("NetDB Management Studio", "An in-memory database has no file to checkpoint. Use Back Up to save a copy.");
            return;
        }
        try { _database.Checkpoint(); MainStatus.Text = "Checkpoint completed."; }
        catch (Exception ex) { ShowError("NetDB Management Studio", $"Checkpoint failed.\n\n{ex.Message}"); }
    }

    private void ShowCheckpointError()
    {
        Exception? error = _database?.LastCheckpointException;
        MessageBox.Show(this, error is null ? "No checkpoint failure has been recorded." :
            $"Most recent checkpoint failure (retained even after a later success):\n\n{error}",
            "Checkpoint diagnostics", MessageBoxButtons.OK, error is null ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
    }

    private void Backup()
    {
        if (_database is null)
        {
            return;
        }
        using var dialog = new SaveFileDialog
        {
            Title = "Back up database",
            Filter = "NetDb databases (*.netdb)|*.netdb|All files (*.*)|*.*",
            DefaultExt = "netdb",
            AddExtension = true,
            OverwritePrompt = true
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }
        if (File.Exists(dialog.FileName + ".log"))
        {
            ShowError("NetDB Management Studio", "A log already exists for this backup path. Choose a different path to avoid replaying unrelated changes.");
            return;
        }
        try { _database.Backup(dialog.FileName); MainStatus.Text = $"Backup saved: {dialog.FileName}"; }
        catch (Exception ex) { ShowError("NetDB Management Studio", $"Backup failed.\n\n{ex.Message}"); }
    }
    #endregion
}
