using Provident.Foundations.NetDb;
using Provident.Foundations.WinForm.Dialogs;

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

    private readonly QueryDialogManager _queries;
    #endregion

    #region Constructor / Dispose Methods
    /// <summary>
    /// Initializes the management studio window.
    /// </summary>
    public MainDialog()
    {
        InitializeComponent();
        _queries = new QueryDialogManager(this, () => _database, UpdateWorkspace, RefreshExplorer, SetDisplayState, ShowError);
        UpdateWorkspace();
    }

    internal void DispatchToUiThread(Action target)
    {
        ContinueInMainThread(target);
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
        AssignCommands();
        HelpMenuAbout.Click += HandleAboutClicked;
    }

    /// <summary>
    /// Removes the event handlers for the dialog. This method is called when the dialog is being disposed and is used 
    /// to clean up any event subscriptions.
    /// </summary>
    protected override void RemoveEventHandlers()
    {
        HelpMenuAbout.Click -= HandleAboutClicked;
        RemoveCommands();
        if (_diagnosticTimer is not null)
        {
            _diagnosticTimer.Tick -= HandleDiagnosticsTimerClick;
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
        UpdateCommandState();

        // Form Title
        Text = !databaseIsOpen ? 
                "NetDB Management Studio" :
                $"NetDb Management Studio - {_database.FileName ?? "In-memory database"}";

        // Status Label.
        MainStatusLabel.Text = !databaseIsOpen ?
            "Ready - No database open" : _queries.IsExecuting ? "Executing query..." :
            $"Connected: {_database!.FileName ?? "in-memory"}";

        // Explorer
        ObjectExplorer.DatabaseTree.Enabled = !_queries.IsExecuting;
        if (_database is null)
        {
            ObjectExplorer.SetDatabase(null);
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (_queries.IsExecuting)
        {
            e.Cancel = true;
            MessageBox.Show(this, "Wait for the current query to finish before closing.", Text,
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        else if (!_queries.CloseAll())
        {
            e.Cancel = true;
        }

        base.OnFormClosing(e);
        if (!e.Cancel)
        {
            ReleaseDatabase();
        }
    }

    /// <summary>
    /// Sets the state of the dialog when it is busy.
    /// </summary>
    protected override void SetPreLoadState()
    {
        Cursor = Cursors.WaitCursor;
        MainMenu.Enabled = false;
        MainToolbar.Enabled = false;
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
        MainToolbar.Enabled = true;
        ExplorerPanel.Enabled = true;
        ExplorerSplitter.Enabled = true;
        ResumeLayout();
    }
    #endregion

    #region Private Event Handlers
    /// <summary>
    /// Handles the event when the diagnostic timer interval occurs.
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private void HandleDiagnosticsTimerClick(object? sender, EventArgs e)
    {
        if (!_queries.IsExecuting && _database?.LastCheckpointException is not null)
        {
            MainStatusLabel.Text = "Checkpoint failure recorded - see Database > Last Checkpoint Error.";
        }
    }
    private void HandleAboutClicked(object? sender, EventArgs e)
    {
        SetPreLoadState();

        AboutDialog dialog = new AboutDialog();
        dialog.ShowDialog(this);
        dialog.Dispose();

        SetState();
        SetPostLoadState();
    }
    #endregion

    #region Private Methods / Functions
    /// <summary>
    /// Creates the diagnostics timer used on the dialog.
    /// </summary>
    private void CreateDiagnosticsTimer()
    {
        try
        {
            _diagnosticTimer = new System.Windows.Forms.Timer(components!) { Interval = 2000, Enabled = true };
            _diagnosticTimer.Tick += HandleDiagnosticsTimerClick;
        }
        catch(Exception ex)
        {

        }
    }

    private void NewDatabase()
    {
        bool canContinue = true;

        if (_database is not null)
        {
            canContinue = GetUserConfirmation(
                "Close Existing Database?",
                "A database is already open. Do you want to close it?");
        }
        if (canContinue)
        {
            string? fileName = DatabaseFileDialogs.SelectNewDatabase(this);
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
                    OpenDatabase(fileName, create: true);
                }
            }
        }
    }

    private void ChooseDatabase()
    {
        if (_database is not null && !GetUserConfirmation("Close Existing Database?", "A database is already open. Do you want to close it?"))
            return;

        string? fileName = DatabaseFileDialogs.SelectExistingDatabase(this);
        if (fileName is not null)
        {
            if (!File.Exists(fileName))
                ShowError("NetDB Management Studio", "The database file you specified does not exist.");
            else
                OpenDatabase(fileName);
        }
    }

    private void OpenDatabase(string? path, bool create = false)
    {
        if (_queries.IsExecuting)
        {
            return;
        }
        if (path is not null && _database?.FileName is string current &&
            string.Equals(Path.GetFullPath(path), current, StringComparison.OrdinalIgnoreCase))
        {
            MainStatusLabel.Text = "This database is already open.";
            return;
        }
        if (!_queries.CloseAll())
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
                try
                {
                    opened.Dispose();
                }
                catch (Exception ex)
                {
                    ShowError(
                        "NetDB Management Studio",
                        $"Could not close the database after opening failed.\n\n{ex.Message}");
                }
            }
        }
    }

    private void CloseDatabase()
    {
        if (_queries.IsExecuting || !_queries.CloseAll())
        {
            return;
        }
        ReleaseDatabase();
        UpdateWorkspace();
    }

    private bool ReleaseDatabase()
    {
        bool success = true;

        Database? dbClosing = _database;
        _database = null;
        if (dbClosing is not null)
        {
            try
            {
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

    private void UpdateWorkspace()
    {
        try
        {
            ObjectExplorer.SetDatabase(_database);
            _explorerDetails?.UpdateItems();
        }
        catch (Exception ex)
        {
            ShowError("NetDB Management Studio", $"Could not refresh Object Explorer.\n\n{ex.Message}");
        }
        SetDisplayState();
    }

    private void RefreshExplorer()
    {
        if (_database is null)
        {
            ObjectExplorer.SetDatabase(null);
            return;
        }

        try
        {
            ObjectExplorer.RefreshDatabaseTree();
            _explorerDetails?.UpdateItems();
        }
        catch (Exception ex)
        {
            ShowError(
                "NetDB Management Studio",
                $"Could not refresh Object Explorer.\n\n{ex.Message}");
        }
    }

    private void CreateTableScript() => _queries.NewQuery("CREATE TABLE [NewTable] (\r\n    [Id] INT PRIMARY KEY\r\n);");

    private void SelectTable() => SelectTable(ObjectExplorer.SelectedTable);

    private void SelectTable(string? name, int? top = null)
    {
        if (name is not null)
        {
            string limit = top is int count ? $"TOP {count} " : string.Empty;
            _queries.NewQuery($"SELECT {limit}* FROM [{name.Replace("]", "]]")}];");
        }
    }

    private void ScriptCreateTable(string? name)
    {
        if (_database is null || name is null)
        {
            return;
        }

        try
        {
            _queries.NewQuery(TableScriptGenerator.Generate(_database, name));
        }
        catch (Exception ex) when (ex is InvalidOperationException or NotSupportedException)
        {
            ShowError("Script CREATE TABLE", ex.Message);
        }
    }

    private void Checkpoint()
    {
        if (_database?.FileName is null)
        {
            ShowError("NetDB Management Studio", "An in-memory database has no file to checkpoint. Use Back Up to save a copy.");
            return;
        }
        try
        {
            _database.Checkpoint();
            MainStatusLabel.Text = "Checkpoint completed.";
        }
        catch (Exception ex)
        {
            ShowError("NetDB Management Studio", $"Checkpoint failed.\n\n{ex.Message}");
        }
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
        try
        {
            _database.Backup(dialog.FileName);
            MainStatusLabel.Text = $"Backup saved: {dialog.FileName}";
        }
        catch (Exception ex)
        {
            ShowError("NetDB Management Studio", $"Backup failed.\n\n{ex.Message}");
        }
    }
    #endregion
}
