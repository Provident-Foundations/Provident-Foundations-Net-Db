using System.Data;
using Provident.Foundations.NetDb;

namespace NetDb.Management.Studio;

/// <summary>
/// Hosts the database explorer and query documents for a single NetDb database.
/// </summary>
public partial class MainDialog : Form
{
    private readonly TreeView explorer = new() { Dock = DockStyle.Fill, HideSelection = false };
    private readonly ToolStripStatusLabel status = new("No database open");
    private readonly List<ToolStripItem> databaseActions = [];
    private Database? database;
    private bool executing;
    private int queryNumber;

    /// <summary>Initializes the management studio window.</summary>
    public MainDialog()
    {
        InitializeComponent();
        BuildWorkspace();
        UpdateWorkspace();
    }

    private void BuildWorkspace()
    {
        var menu = new MenuStrip();
        var file = new ToolStripMenuItem("&File");
        file.DropDownItems.Add("New &Database...", null, (_, _) => NewDatabase());
        file.DropDownItems.Add("New &In-Memory Database", null, (_, _) => OpenDatabase(null));
        file.DropDownItems.Add("&Open Database...", null, (_, _) => ChooseDatabase());
        databaseActions.Add(file.DropDownItems.Add("&Close Database", null, (_, _) => CloseDatabase()));
        file.DropDownItems.Add(new ToolStripSeparator());
        databaseActions.Add(file.DropDownItems.Add("New &Query", null, (_, _) => NewQuery()));
        databaseActions.Add(file.DropDownItems.Add("Open &SQL File...", null, (_, _) => OpenSqlFile()));
        file.DropDownItems.Add("&Save Query", null, (_, _) => ActiveQuery()?.Save(false));
        file.DropDownItems.Add("Save Query &As...", null, (_, _) => ActiveQuery()?.Save(true));
        file.DropDownItems.Add(new ToolStripSeparator());
        file.DropDownItems.Add("E&xit", null, (_, _) => Close());

        var databaseMenu = new ToolStripMenuItem("&Database");
        databaseActions.Add(databaseMenu.DropDownItems.Add("&Create Table Script", null, (_, _) => CreateTableScript()));
        databaseActions.Add(databaseMenu.DropDownItems.Add("&Refresh Explorer", null, (_, _) => RefreshExplorer()));
        databaseActions.Add(databaseMenu.DropDownItems.Add("&Checkpoint", null, (_, _) => Checkpoint()));
        databaseActions.Add(databaseMenu.DropDownItems.Add("Last Checkpoint &Error...", null, (_, _) => ShowCheckpointError()));
        databaseActions.Add(databaseMenu.DropDownItems.Add("&Back Up...", null, (_, _) => Backup()));
        var queryMenu = new ToolStripMenuItem("&Query");
        var execute = new ToolStripMenuItem("&Execute", null, (_, _) => ExecuteActiveQuery())
        {
            ShortcutKeys = Keys.F5
        };
        databaseActions.Add(execute);
        queryMenu.DropDownItems.Add(execute);
        var window = new ToolStripMenuItem("&Window");
        window.DropDownItems.Add("&Cascade", null, (_, _) => LayoutMdi(MdiLayout.Cascade));
        window.DropDownItems.Add("Tile &Horizontal", null, (_, _) => LayoutMdi(MdiLayout.TileHorizontal));
        window.DropDownItems.Add("Tile &Vertical", null, (_, _) => LayoutMdi(MdiLayout.TileVertical));
        menu.MdiWindowListItem = window;
        menu.Items.AddRange([file, databaseMenu, queryMenu, window]);
        MainMenuStrip = menu;

        var toolbar = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden };
        toolbar.Items.Add("Open Database", null, (_, _) => ChooseDatabase());
        databaseActions.Add(toolbar.Items.Add("New Query", null, (_, _) => NewQuery()));
        databaseActions.Add(toolbar.Items.Add("Execute (F5)", null, (_, _) => ExecuteActiveQuery()));
        databaseActions.Add(toolbar.Items.Add("Refresh", null, (_, _) => RefreshExplorer()));

        var explorerPanel = new Panel { Dock = DockStyle.Left, Width = 260, Padding = new Padding(3) };
        var explorerTitle = new Label { Text = "Object Explorer", Dock = DockStyle.Top, Height = 25, Font = new Font(Font, FontStyle.Bold) };
        explorerPanel.Controls.Add(explorer);
        explorerPanel.Controls.Add(explorerTitle);
        var explorerMenu = new ContextMenuStrip();
        explorerMenu.Items.Add("New query", null, (_, _) => NewQuery());
        explorerMenu.Items.Add("Create table script", null, (_, _) => CreateTableScript());
        explorerMenu.Items.Add("Select rows", null, (_, _) => SelectTable());
        explorerMenu.Items.Add("Refresh", null, (_, _) => RefreshExplorer());
        explorerMenu.Opening += (_, e) =>
        {
            explorerMenu.Items[0].Enabled = database is not null && !executing;
            explorerMenu.Items[1].Enabled = database is not null && !executing;
            explorerMenu.Items[2].Enabled = database is not null && !executing && explorer.SelectedNode?.Tag is string;
            explorerMenu.Items[3].Enabled = database is not null && !executing;
        };
        explorer.ContextMenuStrip = explorerMenu;
        explorer.NodeMouseClick += (_, e) => explorer.SelectedNode = e.Node;
        explorer.NodeMouseDoubleClick += (_, _) => SelectTable();

        var statusBar = new StatusStrip();
        statusBar.Items.Add(status);
        Controls.Add(new Splitter { Dock = DockStyle.Left, Width = 4 });
        Controls.Add(explorerPanel);
        Controls.Add(toolbar);
        Controls.Add(menu);
        Controls.Add(statusBar);
        var diagnosticsTimer = new System.Windows.Forms.Timer(components!) { Interval = 2000, Enabled = true };
        diagnosticsTimer.Tick += (_, _) =>
        {
            if (!executing && database?.LastCheckpointException is not null)
            {
                status.Text = "Checkpoint failure recorded - see Database > Last Checkpoint Error.";
            }
        };
        FormClosing += MainDialog_FormClosing;
    }

    private void NewDatabase()
    {
        using var dialog = new SaveFileDialog
        {
            Title = "Create NetDb database",
            Filter = "NetDb databases (*.netdb)|*.netdb|All files (*.*)|*.*",
            DefaultExt = "netdb",
            AddExtension = true,
            OverwritePrompt = false
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }
        if (File.Exists(dialog.FileName) || File.Exists(dialog.FileName + ".log"))
        {
            ShowError("The database file or its log already exists. Open it instead, or choose another name.");
            return;
        }
        OpenDatabase(dialog.FileName, create: true);
    }

    private void ChooseDatabase()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Open NetDb database",
            Filter = "NetDb databases (*.netdb)|*.netdb|All files (*.*)|*.*",
            CheckFileExists = true
        };
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            OpenDatabase(dialog.FileName);
        }
    }

    private void OpenDatabase(string? path, bool create = false)
    {
        if (executing)
        {
            return;
        }
        if (path is not null && database?.FileName is string current &&
            string.Equals(Path.GetFullPath(path), current, StringComparison.OrdinalIgnoreCase))
        {
            status.Text = "This database is already open.";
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
            database = opened;
            opened = null;
            UpdateWorkspace();
            RefreshExplorer();
            if (database.DiscardedLogTailBytes > 0)
            {
                MessageBox.Show(this, $"Recovery removed {database.DiscardedLogTailBytes} incomplete log bytes. " +
                    "A damaged record length can also appear incomplete. Review the database before continuing.",
                    "Recovery notice", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        catch (Exception ex)
        {
            ShowError($"Could not open the database.\n\n{ex.Message}");
            UpdateWorkspace();
        }
        finally
        {
            if (opened is not null)
            {
                try { opened.Dispose(); }
                catch (Exception ex) { ShowError($"Could not close the database after opening failed.\n\n{ex.Message}"); }
            }
        }
    }

    private void CloseDatabase()
    {
        if (executing || !CloseDocuments())
        {
            return;
        }
        ReleaseDatabase();
        UpdateWorkspace();
    }

    private bool ReleaseDatabase()
    {
        Database? old = database;
        database = null;
        if (old is null)
        {
            return true;
        }
        try
        {
            old.Dispose();
            return true;
        }
        catch (Exception ex)
        {
            ShowError($"The database closed, but its final checkpoint failed. Reopen it to recover the log.\n\n{ex.Message}");
            return false;
        }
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

    private void MainDialog_FormClosing(object? sender, FormClosingEventArgs e)
    {
        if (executing)
        {
            e.Cancel = true;
            MessageBox.Show(this, "Wait for the current query to finish before closing.", Text,
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (!CloseDocuments())
        {
            e.Cancel = true;
            return;
        }
        ReleaseDatabase();
    }

    private void UpdateWorkspace()
    {
        foreach (ToolStripItem item in databaseActions)
        {
            item.Enabled = database is not null && !executing;
        }
        explorer.Enabled = !executing;
        Text = database is null ? "NetDb Management Studio" :
            $"NetDb Management Studio - {database.FileName ?? "In-memory database"}";
        status.Text = database is null ? "No database open" : executing ? "Executing query..." :
            $"Connected: {database.FileName ?? "in-memory"}";
        if (database is null)
        {
            explorer.Nodes.Clear();
        }
    }

    private void RefreshExplorer()
    {
        if (database is null || executing)
        {
            return;
        }
        try
        {
            TreeNode root = database.Read(() =>
            {
                var node = new TreeNode(database.FileName is null ? "In-memory database" : Path.GetFileName(database.FileName));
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
            explorer.BeginUpdate();
            try
            {
                explorer.Nodes.Clear();
                explorer.Nodes.Add(root);
                root.Expand();
                root.Nodes[0].Expand();
            }
            finally { explorer.EndUpdate(); }
        }
        catch (Exception ex)
        {
            ShowError($"Could not refresh Object Explorer.\n\n{ex.Message}");
        }
    }

    private void NewQuery(string? sql = null, string? fileName = null)
    {
        if (database is null || executing)
        {
            return;
        }
        var query = new QueryDocument(++queryNumber, sql, fileName) { MdiParent = this };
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
            ShowError($"Could not open the SQL file.\n\n{ex.Message}");
        }
    }

    private void CreateTableScript() => NewQuery("CREATE TABLE [NewTable] (\r\n    [Id] INT PRIMARY KEY\r\n);");

    private void SelectTable()
    {
        if (explorer.SelectedNode?.Tag is string name)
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
        if (database is null || executing)
        {
            return;
        }
        string sql = query.SelectedSql;
        if (string.IsNullOrWhiteSpace(sql))
        {
            ShowError("Enter or select a SQL statement to execute.");
            return;
        }
        executing = true;
        query.SetExecuting(true);
        UpdateWorkspace();
        Database target = database;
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
            executing = false;
            query.SetExecuting(false);
            UpdateWorkspace();
            RefreshExplorer();
        }
    }

    private void Checkpoint()
    {
        if (database?.FileName is null)
        {
            ShowError("An in-memory database has no file to checkpoint. Use Back Up to save a copy.");
            return;
        }
        try { database.Checkpoint(); status.Text = "Checkpoint completed."; }
        catch (Exception ex) { ShowError($"Checkpoint failed.\n\n{ex.Message}"); }
    }

    private void ShowCheckpointError()
    {
        Exception? error = database?.LastCheckpointException;
        MessageBox.Show(this, error is null ? "No checkpoint failure has been recorded." :
            $"Most recent checkpoint failure (retained even after a later success):\n\n{error}",
            "Checkpoint diagnostics", MessageBoxButtons.OK, error is null ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
    }

    private void Backup()
    {
        if (database is null)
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
            ShowError("A log already exists for this backup path. Choose a different path to avoid replaying unrelated changes.");
            return;
        }
        try { database.Backup(dialog.FileName); status.Text = $"Backup saved: {dialog.FileName}"; }
        catch (Exception ex) { ShowError($"Backup failed.\n\n{ex.Message}"); }
    }

    private void ShowError(string message) => MessageBox.Show(this, message, "NetDb Management Studio",
        MessageBoxButtons.OK, MessageBoxIcon.Error);
}
