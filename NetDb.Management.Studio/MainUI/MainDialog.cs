using NetDb.Management.Studio.Controls;
using NetDb.Management.Studio.Properties;
using NetDb.Management.Studio.TableData;
using NetDb.Management.Studio.TableDesigner;
using Provident.Foundations.Common;
using Provident.Foundations.WinForm.Dialogs;
using System.Diagnostics;

namespace NetDb.Management.Studio.MainUI;

/// <summary>
/// Hosts the database explorer and query documents for a single NetDb database.
/// </summary> 
public partial class MainDialog : ProvidentDialogBase
{
#pragma warning disable CS4014 // Because this call is not awaited, execution of the current method continues before the call is completed

    #region Private Member Declarations
    /// <summary>
    /// The database management instance.
    /// </summary>
    private DatabaseInstanceManager? _dbManager;

    /// <summary>
    /// The diagnostic timer.
    /// </summary>
    private System.Windows.Forms.Timer? _diagnosticTimer;

    /// <summary>
    /// The query dialog interction manager.
    /// </summary>
    private readonly QueryDialogManager _queries;

    /// <summary>
    /// The table designer interaction manager.
    /// </summary>
    private readonly TableDesignerManager _designers;
    private readonly TableDataManager _tableData;

    /// <summary>
    /// The object explorer details dialog instance.
    /// </summary>
    private ExplorerDetailsWindow? _detailsDialog;

    /// <summary>
    /// Visibility of the object explorer.
    /// </summary>
    private bool _explorerVisible = false;
    private bool _shutdownPending;
    private bool _allowFormClose;
    private Font? _executeFont;

    private const string PfUrl = "https://samjones.azurewebsites.net";
    private const string SqlReferenceFolder = "SqlReference";
    private const string GitGHubUrl = "https://github.com/gpburdell74/Provident-Foundations-Net-Db";
    #endregion

    #region Constructor / Dispose Methods
    /// <summary>
    /// Initializes a new instance of the <see cref="MainDialog"/> class.
    /// </summary>
    /// <remarks>
    /// This is the default constructor.
    /// </remarks>
    public MainDialog() : this(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Provident Foundations", "NetDb Management Studio"))
    {
    }

    internal MainDialog(string recentFilesDirectory)
    {
        InitializeComponent();
        InitializeRecentFiles(recentFilesDirectory);
        MainMenu.Renderer = StudioToolStripRenderer.Instance;
        MainToolbar.Renderer = StudioToolStripRenderer.Instance;
        _executeFont = new Font(MainToolbar.Font, FontStyle.Bold);
        ExecuteButton.Font = _executeFont;
        ExecuteButton.Padding = new Padding(6, 2, 6, 2);
        ExecuteButton.ToolTipText = "Execute selected SQL or the entire query (F5).";
        CreateNewDbButton.DisplayStyle = ToolStripItemDisplayStyle.ImageAndText;
        CreateNewDbButton.Text = "New Database";
        OpenDbButton.DisplayStyle = ToolStripItemDisplayStyle.ImageAndText;
        OpenDbButton.Text = "Open";
        NewQueryButton.Padding = new Padding(4, 2, 4, 2);
        ParseButton.DisplayStyle = ToolStripItemDisplayStyle.ImageAndText;
        ParseButton.Text = "Parse";
        ParseButton.Padding = new Padding(4, 2, 4, 2);
        _dbManager = new DatabaseInstanceManager();
        _queries = new QueryDialogManager(this, () => _dbManager.Database, UpdateWorkspace, RefreshExplorer, SetDisplayState, ShowError, ScriptSelectedTable, RecordRecentSql);
        _designers = new TableDesignerManager(this, () => _dbManager.Database, RefreshExplorer, SetDisplayState, ShowError);
        _tableData = new TableDataManager(this, () => _dbManager.Database, SetDisplayState, ShowError);
        UpdateWorkspace();
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (!IsDisposed && disposing)
        {
            _detailsDialog?.Close();
            _detailsDialog?.Dispose();
            _dbManager?.Dispose();
            _diagnosticTimer?.Dispose();
            components?.Dispose();
            _executeFont?.Dispose();
        }

        _executeFont = null;
        _detailsDialog = null;
        _dbManager = null;
        _diagnosticTimer = null;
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
        FileMenuCreateNewDb.Click += HandleFileMenuCreateNewDbClicked;
        FileMenuOpenDb.Click += HandleFileMenuOpenDbClicked;
        FileMenuCloseDb.Click += HandleFileMenuCloseDbClicked;
        FileMenuCheckpoint.Click += HandleFileMenuCheckpointClicked;
        FileMenuReload.Click += HandleFileMenuReloadClicked;
        FileMenuNewQuery.Click += HandleFileMenuNewQueryClicked;
        FileMenuOpenQueryFile.Click += HandleFileMenuOpenQueryClicked;
        FileMenuSaveQuery.Click += HandleFileMenuSaveQueryClicked;
        FileMenuSaveQueryAs.Click += HandleFileMenuSaveQueryAsClicked;
        FileMenuSaveAll.Click += HandleFileMenuSaveAllClicked;
        FileMenuExit.Click += HandleFileMenuExitClicked;

        // Database Menu
        DatabaseMenuCreateTableScript.Click += HandleCreateTableScriptClicked;
        DatabaseMenuNewTable.Click += HandleCreateTableClicked;
        DatabaseMenuDesignTable.Click += HandleDesignTableMenuClicked;
        DatabaseMenuEditRows.Click += HandleEditRowsMenuClicked;
        DatabaseMenu.DropDownOpening += HandleDatabaseMenuOpening;
        DatabaseMenuRefreshExplorer.Click += HandleRefreshExplorerClicked;
        DatabaseMenuLastCheckpointError.Click += HandleLastCheckpointErrorClicked;
        DatabaseMenuBackup.Click += HandleBackupClicked;
        DatabaseMenuImport.Click += HandleImportClicked;
        DatabaseMenuExport.Click += HandleExoportClicked;

        // View Menu
        ViewMenuObjectExplorer.Click += HandleViewMenuObjectExplorerClicked;
        ViewMenuObjectExplorerDetails.Click += HandleViewMenuExplorerDetailsClicked;
        ViewMenuOutput.Click += HandleViewMenuOutputClicked;
        ViewMenuErrorList.Click += HandleViewMenuErrorListClicked;

        // Window Menu
        WindowMenuCascade.Click += HandleWindowMenuCascadeClicked;
        WindowMenuTileHorizontal.Click += HandleWindowMenuTileHorizontalClicked;
        WindowMenuTileVertical.Click += HandleWindowMenuTileVerticalClicked;
        WindowMenuCloseAll.Click += HandleWindowMenuCloseAllClicked;

        // Help Menu
        HelpMenuSqlReference.Click += HandleHelpMenuSqlReferenceClicked;
        HelpMenuProvidentFoundations.Click += HandleHelpMenuProvidentFoundationsClicked;
        HelpMenuAbout.Click += HandleAboutClicked;

        // Main Toolbar
        CreateNewDbButton.Click += HandleFileMenuCreateNewDbClicked;
        OpenDbButton.Click += HandleFileMenuOpenDbClicked;
        CheckpointButton.Click += HandleFileMenuCheckpointClicked;
        ReloadDbButton.Click += HandleFileMenuReloadClicked;
        NewQueryButton.Click += HandleFileMenuNewQueryClicked;
        SaveButton.Click += HandleFileMenuSaveQueryClicked;
        SaveAllButton.Click += HandleFileMenuSaveAllClicked;
        ExecuteButton.Click += HandleExecuteQueryClicked;
        ParseButton.Click += HandleParseQueryClicked;

        // Object Explorer Events
        ObjectExplorer.NewQueryRequested += HandleFileMenuNewQueryClicked;
        ObjectExplorer.CreateTableRequested += HandleCreateTableClicked;
        ObjectExplorer.SelectRowsRequested += HandleSelectRowsClicked;
        ObjectExplorer.SelectTopRowsRequested += HandleSelectTopRowsClicked;
        ObjectExplorer.EditRowsRequested += HandleEditRowsClicked;
        ObjectExplorer.DesignTableRequested += HandleDesignTableClicked;
        ObjectExplorer.ScriptTableRequested += HandleScriptTableRequested;
        ObjectExplorer.RefreshRequested += HandleRefreshExplorerClicked;
        ObjectExplorer.CloseRequested += HandleFileMenuCloseDbClicked;
    }

    /// <summary>
    /// Removes the event handlers for the dialog. This method is called when the dialog is being disposed and is used 
    /// to clean up any event subscriptions.
    /// </summary>
    protected override void RemoveEventHandlers()
    {
        // File Menu
        FileMenuCreateNewDb.Click -= HandleFileMenuCreateNewDbClicked;
        FileMenuOpenDb.Click -= HandleFileMenuOpenDbClicked;
        FileMenuCloseDb.Click -= HandleFileMenuCloseDbClicked;
        FileMenuCheckpoint.Click -= HandleFileMenuCheckpointClicked;
        FileMenuReload.Click -= HandleFileMenuReloadClicked;
        FileMenuNewQuery.Click -= HandleFileMenuNewQueryClicked;
        FileMenuOpenQueryFile.Click -= HandleFileMenuOpenQueryClicked;
        FileMenuSaveQuery.Click -= HandleFileMenuSaveQueryClicked;
        FileMenuSaveQueryAs.Click -= HandleFileMenuSaveQueryAsClicked;
        FileMenuSaveAll.Click -= HandleFileMenuSaveAllClicked;
        FileMenuExit.Click -= HandleFileMenuExitClicked;

        // Database Menu
        DatabaseMenuCreateTableScript.Click -= HandleCreateTableScriptClicked;
        DatabaseMenuNewTable.Click -= HandleCreateTableClicked;
        DatabaseMenuDesignTable.Click -= HandleDesignTableMenuClicked;
        DatabaseMenuEditRows.Click -= HandleEditRowsMenuClicked;
        DatabaseMenu.DropDownOpening -= HandleDatabaseMenuOpening;
        DatabaseMenuRefreshExplorer.Click -= HandleRefreshExplorerClicked;
        DatabaseMenuLastCheckpointError.Click -= HandleLastCheckpointErrorClicked;
        DatabaseMenuBackup.Click -= HandleBackupClicked;
        DatabaseMenuImport.Click -= HandleImportClicked;
        DatabaseMenuExport.Click -= HandleExoportClicked;

        // View Menu
        ViewMenuObjectExplorer.Click -= HandleViewMenuObjectExplorerClicked;
        ViewMenuObjectExplorerDetails.Click -= HandleViewMenuExplorerDetailsClicked;
        ViewMenuOutput.Click -= HandleViewMenuOutputClicked;
        ViewMenuErrorList.Click -= HandleViewMenuErrorListClicked;

        // Window Menu
        WindowMenuCascade.Click -= HandleWindowMenuCascadeClicked;
        WindowMenuTileHorizontal.Click -= HandleWindowMenuTileHorizontalClicked;
        WindowMenuTileVertical.Click -= HandleWindowMenuTileVerticalClicked;
        WindowMenuCloseAll.Click -= HandleWindowMenuCloseAllClicked;

        // Help Menu
        HelpMenuSqlReference.Click -= HandleHelpMenuSqlReferenceClicked;
        HelpMenuProvidentFoundations.Click -= HandleHelpMenuProvidentFoundationsClicked;
        HelpMenuAbout.Click -= HandleAboutClicked;

        // Main Toolbar
        CreateNewDbButton.Click -= HandleFileMenuCreateNewDbClicked;
        OpenDbButton.Click -= HandleFileMenuOpenDbClicked;
        CheckpointButton.Click -= HandleFileMenuCheckpointClicked;
        ReloadDbButton.Click -= HandleFileMenuReloadClicked;
        NewQueryButton.Click -= HandleFileMenuNewQueryClicked;
        SaveButton.Click -= HandleFileMenuSaveQueryClicked;
        SaveAllButton.Click -= HandleFileMenuSaveAllClicked;
        ExecuteButton.Click -= HandleExecuteQueryClicked;
        ParseButton.Click -= HandleParseQueryClicked;

        // Object Explorer Events
        ObjectExplorer.NewQueryRequested -= HandleFileMenuNewQueryClicked;
        ObjectExplorer.CreateTableRequested -= HandleCreateTableClicked;
        ObjectExplorer.SelectRowsRequested -= HandleSelectRowsClicked;
        ObjectExplorer.SelectTopRowsRequested -= HandleSelectTopRowsClicked;
        ObjectExplorer.EditRowsRequested -= HandleEditRowsClicked;
        ObjectExplorer.DesignTableRequested -= HandleDesignTableClicked;
        ObjectExplorer.ScriptTableRequested -= HandleScriptTableRequested;
        ObjectExplorer.RefreshRequested -= HandleRefreshExplorerClicked;
        ObjectExplorer.CloseRequested -= HandleFileMenuCloseDbClicked;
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
    /// Sets the display state for the dialog. This method is called to update the visibility and enabled/disabled state of controls based on the current state of the database and execution status. Menu items and toolbar buttons that work with the database are hidden while it is closed.
    /// </summary>
    protected override void SetDisplayState()
    {
        bool databaseIsOpen = _dbManager is not null && _dbManager.IsOpen;
        bool executing = _queries.IsExecuting;
        bool available = databaseIsOpen && !executing;
        bool hasQuery = _queries.ActiveQuery is not null;
        bool hasDocuments = _queries.HasDocuments;
        bool dirty = _queries.HasUnsavedQueries;

        // File Menu: items that work with the database are only visible while one is open.
        FileMenuCloseDb.Visible = databaseIsOpen;
        FileMenuCheckpoint.Visible = databaseIsOpen;
        FileMenuReload.Visible = databaseIsOpen;
        FileMenuDbDiv.Visible = databaseIsOpen;
        FileMenuNewQuery.Visible = databaseIsOpen;
        NewQueryButton.Enabled = databaseIsOpen;
        FileMenuOpenQueryFile.Visible = databaseIsOpen;
        FileMenuDbIoDiv.Visible = databaseIsOpen;
        FileMenuQueryIoDiv.Visible = true;
        FileMenuSaveQuery.Visible = databaseIsOpen;
        FileMenuSaveQueryAs.Visible = databaseIsOpen;
        FileMenuSaveAll.Visible = databaseIsOpen;

        // Toolbar: only the create and open buttons are visible while no database is open.
        CheckpointButton.Visible = databaseIsOpen;
        ReloadDbButton.Visible = databaseIsOpen;
        ToolDbDiv.Visible = databaseIsOpen;
        NewQueryButton.Visible = databaseIsOpen;
        ToolQueryDiv.Visible = databaseIsOpen;
        ExecuteButton.Visible = databaseIsOpen;
        ToolExecuteDiv.Visible = databaseIsOpen;
        ParseButton.Visible = databaseIsOpen;
        ToolStripParseDivider.Visible = databaseIsOpen;
        SaveButton.Visible = databaseIsOpen;
        SaveAllButton.Visible = databaseIsOpen;
        ToolLastDiv.Visible = databaseIsOpen;

        ExplorerPanel.Visible = _explorerVisible;
        ExplorerSplitter.Visible = _explorerVisible;
        ViewMenu.Visible = databaseIsOpen;
        ViewMenuObjectExplorer.Visible = databaseIsOpen;
        ViewMenuObjectExplorer.Checked = _explorerVisible;
        ViewMenuObjectExplorerDetails.Visible = databaseIsOpen;
        ViewMenuObjectExplorerDetails.Enabled = databaseIsOpen;
        ViewMenuDiv.Visible = databaseIsOpen;
        ViewMenuOutput.Visible = databaseIsOpen;
        ViewMenuErrorList.Visible = databaseIsOpen;
        ViewMenuOutput.Enabled = hasQuery;
        ViewMenuErrorList.Enabled = _queries.ActiveQuery?.HasError == true;
        DatabaseMenu.Visible = databaseIsOpen;
        DatabaseMenu.Enabled = available;

        FileMenuCreateNewDb.Enabled = FileMenuOpenDb.Enabled = !executing;
        CreateNewDbButton.Enabled = OpenDbButton.Enabled = !executing;
        FileMenuCloseDb.Enabled = available;
        FileMenuCheckpoint.Enabled = CheckpointButton.Enabled = available && _dbManager?.DatabaseFileName is not null;
        FileMenuReload.Enabled = ReloadDbButton.Enabled = available && _dbManager?.DatabaseFileName is not null;
        UpdateRecentMenuState(available, executing);
        FileMenuSaveQuery.Enabled = FileMenuSaveQueryAs.Enabled = SaveButton.Enabled = hasQuery && !executing;
        FileMenuSaveAll.Enabled = SaveAllButton.Enabled = dirty && !executing;
        ExecuteButton.Enabled = hasQuery && available;
        ParseButton.Enabled = hasQuery && !executing;
        WindowMenuCascade.Enabled = WindowMenuTileHorizontal.Enabled = WindowMenuTileVertical.Enabled = hasDocuments && !executing;
        WindowMenuCloseAll.Enabled = hasDocuments && !executing;

        // Form Title
        Text = !databaseIsOpen ?
                Resources.ApplicationTitle :
                Resources.ApplicationTitle + $" - {_dbManager?.DatabaseFileName}";

        // Status Label.
        if (!databaseIsOpen)
        {
            MainStatusLabel.Text = Resources.StatusReady;
        }
        else
        {
            if (_queries.IsExecuting)
            {
                MainStatusLabel.Text = Resources.StatusExecutingQuery;
            }
            else
            {
                MainStatusLabel.Text = Resources.StatusDatabaseOpen;
            }
        }

        // View Menu
        ViewMenuObjectExplorer.Enabled = databaseIsOpen;
        ViewMenuObjectExplorerDetails.Enabled = databaseIsOpen;

        // Object Explorer
        if (!databaseIsOpen)
        {
            ObjectExplorer.Visible = false;
        }
        else
        {
            ObjectExplorer.Visible = _explorerVisible;
            if (_explorerVisible)
            {
                ObjectExplorer.DatabaseTree.Focus();
            }
            ObjectExplorer.DatabaseTree.Enabled = !_queries.IsExecuting;
            if (_dbManager is null || !_dbManager.IsOpen)
            {
                ObjectExplorer.SetDatabase(null);
            }
        }
        UpdateWorkspace();
    }

    /// <summary>
    /// Occurs just before the form cloes to give the user a chance to cancel the close of the dialog.
    /// </summary>
    /// <param name="e"></param>
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!_allowFormClose)
        {
            e.Cancel = true;
            if (!_shutdownPending)
            {
                _shutdownPending = true;
                _ = CompleteShutdownAsync();
            }
        }
        base.OnFormClosing(e);
    }

    private async Task CompleteShutdownAsync()
    {
        bool closeForm = false;
        try
        {
            await _queries.CancelAndWaitAsync();
            if (!_queries.CloseAll())
            {
                return;
            }

            if (_dbManager is not null)
            {
                OperationResult result = await _dbManager.CloseDatabaseAsync();
                if (!result.Success)
                {
                    ShowError(Resources.ApplicationTitle,
                        "The database could not be confirmed saved and closed. It has been closed; reopen it to recover from its change log before exiting.\n\n" + result.Message);
                    UpdateWorkspace();
                    SetState();
                    return;
                }
            }

            closeForm = true;
        }
        catch (Exception ex)
        {
            ShowError(Resources.ApplicationTitle, $"The application could not complete its safe shutdown.\n\n{ex.Message}");
        }
        finally
        {
            _shutdownPending = false;
        }

        if (closeForm)
        {
            _allowFormClose = true;
            Close();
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

    #region File Menu
    /// <summary>
    /// Handles the event when the File -> Create New menu item or Toolbar Create New button is clicked.
    /// </summary>
    /// <param name="sender">
    /// The reference to the object raising the event.
    /// </param>
    /// <param name="e">
    /// An <see cref="EventArgs"/> event arguments instance containing the event data.
    /// </param>
    private void HandleFileMenuCreateNewDbClicked(object? sender, EventArgs e)
    {
        bool nothingOpenOrCanClose = true;

        if (_dbManager is not null && CheckIfQueriesExecuting())
        {
            SetPreLoadState();

            // Prompt the user to close the current file if one is open.
            if (_dbManager.IsOpen)
            {
                nothingOpenOrCanClose = AskToCloseCurrentDatabase();
            }

            if (nothingOpenOrCanClose)
            {
                // Show a "Save As" dialog to get the file name for the new database file.
                string? fileName = DatabaseFileDialogs.SelectNewDatabase(this);
                if (fileName is not null)
                {
                    SetPreLoadState();
                    // Fire and forget async method.
                    PerformNewDbCreationAsync(fileName);
                }
                else
                {
                    SetPostLoadState();
                    SetState();
                }
            }
            else
            {
                SetPostLoadState();
                SetState();
            }
        }
        else
        {
            SetPostLoadState();
            SetState();
        }
    }

    /// <summary>
    /// Handles the event when the File -> Open menu item or Toolbar Open button is clicked.
    /// </summary>
    /// <param name="sender">
    /// The reference to the object raising the event.
    /// </param>
    /// <param name="e">
    /// An <see cref="EventArgs"/> event arguments instance containing the event data.
    /// </param>
    private void HandleFileMenuOpenDbClicked(object? sender, EventArgs e)
    {
        if (!CheckIfQueriesExecuting())
        {
            ShowError(Resources.ApplicationTitle, Resources.ErrorWaitForQueriesToFinish);
            SetPostLoadState();
            SetState();
        }
        else
        {
            SetPreLoadState();
            string? fileName = DatabaseFileDialogs.SelectExistingDatabase(this);
            if (fileName is not null)
            {
                PerformOpenDatabaseAsync(fileName);
            }
            else
            {
                SetPostLoadState();
                SetState();
            }
        }
    }

    /// <summary>
    /// Handles the event when the File -> Close menu item is clicked.
    /// </summary>
    /// <param name="sender">
    /// The reference to the object raising the event.
    /// </param>
    /// <param name="e">
    /// An <see cref="EventArgs"/> event arguments instance containing the event data.
    /// </param>
    private void HandleFileMenuCloseDbClicked(object? sender, EventArgs e)
    {
        SetPreLoadState();
        if (!CheckIfQueriesExecuting())
        {
            SetPostLoadState();
            SetState();
        }
        else if (_dbManager is not null && _dbManager.IsOpen)
        {
            PerformCloseDatabaseAsync();
        }
        else
        {
            UpdateWorkspace();
            SetPostLoadState();
            SetState();
        }
    }

    /// <summary>
    /// Handles the event when the File -> Checkpoint menu item is clicked.
    /// </summary>
    /// <param name="sender">
    /// The reference to the object raising the event.
    /// </param>
    /// <param name="e">
    /// An <see cref="EventArgs"/> event arguments instance containing the event data.
    /// </param>
    private void HandleFileMenuCheckpointClicked(object? sender, EventArgs e)
    {
        SetPreLoadState();

        if (_dbManager is not null && _dbManager.IsOpen)
        {
            PerformCheckpointAsync();
        }
        else
        {
            UpdateWorkspace();
            SetPostLoadState();
            SetState();
        }
    }

    /// <summary>
    /// Handles the event when the File -> Reload menu item is clicked.
    /// </summary>
    /// <param name="sender">
    /// The reference to the object raising the event.
    /// </param>
    /// <param name="e">
    /// An <see cref="EventArgs"/> event arguments instance containing the event data.
    /// </param>
    private void HandleFileMenuReloadClicked(object? sender, EventArgs e)
    {
        if (!CheckIfQueriesExecuting())
        {
            UpdateWorkspace();
            SetPostLoadState();
            SetState();
        }
        else
        {
            SetPreLoadState();
            bool canContinue = GetUserConfirmation(
                Resources.TitleReloadDatabase,
                Resources.ReloadDatabasePrompt);
            if (canContinue)
            {
                PerformReloadDatabaseAsync();
            }
            else
            {
                UpdateWorkspace();
                SetPostLoadState();
                SetState();
            }
        }
    }

    /// <summary>
    /// Handles the event when the File -> New Query menu item is clicked.
    /// </summary>
    /// <param name="sender">
    /// The reference to the object raising the event.
    /// </param>
    /// <param name="e">
    /// An <see cref="EventArgs"/> event arguments instance containing the event data.
    /// </param>
    private void HandleFileMenuNewQueryClicked(object? sender, EventArgs e)
    {
        SetPreLoadState();

        _queries.NewQuery();

        UpdateWorkspace();
        SetPostLoadState();
        SetState();
    }

    /// <summary>
    /// Handles the event when the File -> Open Query menu item is clicked.
    /// </summary>
    /// <param name="sender">
    /// The reference to the object raising the event.
    /// </param>
    /// <param name="e">
    /// An <see cref="EventArgs"/> event arguments instance containing the event data.
    /// </param>
    private void HandleFileMenuOpenQueryClicked(object? sender, EventArgs e)
    {
        SetPreLoadState();

        _queries.OpenSqlFile();

        UpdateWorkspace();
        SetPostLoadState();
        SetState();

    }

    /// <summary>
    /// Handles the event when the File -> Save Query menu item is clicked.
    /// </summary>
    /// <param name="sender">
    /// The reference to the object raising the event.
    /// </param>
    /// <param name="e">
    /// An <see cref="EventArgs"/> event arguments instance containing the event data.
    /// </param>
    private void HandleFileMenuSaveQueryClicked(object? sender, EventArgs e)
    {

        SetPreLoadState();

        _queries.ActiveQuery?.Save(false);

        UpdateWorkspace();
        SetPostLoadState();
        SetState();
    }

    /// <summary>
    /// Handles the event when the File -> Save Query As menu item is clicked.
    /// </summary>
    /// <param name="sender">
    /// The reference to the object raising the event.
    /// </param>
    /// <param name="e">
    /// An <see cref="EventArgs"/> event argumen
    private void HandleFileMenuSaveQueryAsClicked(object? sender, EventArgs e)
    {
        SetPreLoadState();

        _queries.ActiveQuery?.Save(true);

        UpdateWorkspace();
        SetPostLoadState();
        SetState();
    }

    /// <summary>
    /// Handles the event when the File -> Save All menu item is clicked.
    /// </summary>
    /// <param name="sender">
    /// The reference to the object raising the event.
    /// </param>
    /// <param name="e">
    /// An <see cref="EventArgs"/> event arguments instance containing the event data.
    /// </param>
    private void HandleFileMenuSaveAllClicked(object? sender, EventArgs e)
    {

        SetPreLoadState();

        _queries.SaveAll();

        UpdateWorkspace();
        SetPostLoadState();
        SetState();
    }

    /// <summary>
    /// Handles the event when the File -> Exit menu item is clicked.
    /// </summary>
    /// <param name="sender">
    /// The reference to the object raising the event.
    /// </param>
    /// <param name="e">
    /// An <see cref="EventArgs"/> event arguments instance containing the event data.
    /// </param>
    private void HandleFileMenuExitClicked(object? sender, EventArgs e) => Close();
    #endregion

    #region Database Menu
    /// <summary>
    /// Handles the event when the Database -> Create Table Script menu item is clicked.
    /// </summary>
    /// <param name="sender">
    /// The reference to the object raising the event.
    /// </param>
    /// <param name="e">
    /// An <see cref="EventArgs"/> event arguments instance containing the event data.
    /// </param>
    private void HandleCreateTableScriptClicked(object? sender, EventArgs e)
    {
        SetPreLoadState();

        _queries.NewQuery("CREATE TABLE [NewTable] \r\n(\t[Id]\t\t INTEGER PRIMARY KEY\r\n\r\n);");

        UpdateWorkspace();
        SetPostLoadState();
        SetState();
    }

    /// <summary>
    /// Handles the event when the Database -> Refresh Explorer menu item is clicked.
    /// </summary>
    /// <param name="sender">
    /// The reference to the object raising the event.
    /// </param>
    /// <param name="e">
    /// An <see cref="EventArgs"/> event arguments instance containing the event data.
    /// </param>
    private void HandleRefreshExplorerClicked(object? sender, EventArgs e)
    {
        SetPreLoadState();

        RefreshExplorer();

        UpdateWorkspace();
        SetPostLoadState();
        SetState();
    }

    /// <summary>
    /// Handles the event when the Database -> View Last Checkpoint Error menu item is clicked.
    /// </summary>
    /// <param name="sender">
    /// The reference to the object raising the event.
    /// </param>
    /// <param name="e">
    /// An <see cref="EventArgs"/> event arguments instance containing the event data.
    /// </param>
    private void HandleLastCheckpointErrorClicked(object? sender, EventArgs e)
    {
        SetPreLoadState();

        ShowCheckpointError();

        UpdateWorkspace();
        SetPostLoadState();
        SetState();
    }

    /// <summary>
    /// Handles the event when the Database -> Backup menu item is clicked.
    /// </summary>
    /// <param name="sender">
    /// The reference to the object raising the event.
    /// </param>
    /// <param name="e">
    /// An <see cref="EventArgs"/> event arguments instance containing the event data.
    /// </param>
    private void HandleBackupClicked(object? sender, EventArgs e)
    {
        SetPreLoadState();

        Backup();

        UpdateWorkspace();
        SetPostLoadState();
        SetState();
    }

    /// <summary>
    /// Handles the event when the Database -> Import... menu item is clicked.
    /// </summary>
    /// <param name="sender">
    /// The reference to the object raising the event.
    /// </param>
    /// <param name="e">
    /// An <see cref="EventArgs"/> event arguments instance containing the event data.
    /// </param>
    private void HandleImportClicked(object? sender, EventArgs e)
    {
        if (_dbManager?.Database is not { } database)
        {
            ShowError("Import Data", "Open a database before importing data.");
            return;
        }

        SetPreLoadState();
        try
        {
            using var dialog = new ImportDialog(database);
            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                RefreshExplorer();
                UpdateWorkspace();
            }
        }
        finally
        {
            SetPostLoadState();
            SetState();
        }
    }

    /// <summary>
    /// Handles the event when the Database -> Export... menu item is clicked.
    /// </summary>
    /// <param name="sender">
    /// The reference to the object raising the event.
    /// </param>
    /// <param name="e">
    /// An <see cref="EventArgs"/> event arguments instance containing the event data.
    /// </param>
    private void HandleExoportClicked(object? sender, EventArgs e)
    {
        SetPreLoadState();

        ExportDialog dialog = new ExportDialog();
        dialog.ShowDialog();
        dialog.Dispose();

        SetPostLoadState();
        SetState();
    }

    #endregion

    #region Table Menu
    #endregion

    #region View Menu

    /// <summary>
    /// Handles the event when the View Menu > Object Explorer menu item is checked.
    /// </summary>
    /// <param name="sender">
    /// The reference to the object raising the event.
    /// </param>
    /// <param name="e">
    /// An <see cref="EventArgs"/> event arguments instance containing the event data.
    /// </param>
    private void HandleViewMenuObjectExplorerClicked(object? sender, EventArgs e)
    {
        ShowExplorer(ViewMenuObjectExplorer.Checked);
    }

    /// <summary>
    /// Handles the event when the View Menu > Object Explorer Details menu item is checked.
    /// </summary>
    /// <param name="sender">
    /// The reference to the object raising the event.
    /// </param>
    /// <param name="e">
    /// An <see cref="EventArgs"/> event arguments instance containing the event data.
    /// </param>
    private void HandleViewMenuExplorerDetailsClicked(object? sender, EventArgs e)
    {
        SetPreLoadState();
        ViewMenuObjectExplorer.Checked = true;

        if (_detailsDialog is null)
        {
            _detailsDialog = new ExplorerDetailsWindow(ObjectExplorer.DatabaseTree);
            _detailsDialog.FormClosed += HandleExplorerDetailsClosed;
            _detailsDialog.Show(this);
        }
        else
        {
            _detailsDialog.UpdateItems();
            _detailsDialog.Update();
            _detailsDialog.Refresh();
            _detailsDialog.BringToFront();
        }

        SetPostLoadState();
        SetState();
    }

    /// <summary>
    /// Handles the event when the View Menu > Output menu item is checked.
    /// </summary>
    /// <param name="sender">
    /// The reference to the object raising the event.
    /// </param>
    /// <param name="e">
    /// An <see cref="EventArgs"/> event arguments instance containing the event data.
    /// </param>
    private void HandleViewMenuOutputClicked(object? sender, EventArgs e)
    {
        _queries.ActiveQuery?.ShowMessages();
    }

    /// <summary>
    /// Handles the event when the View Menu > Error List menu item is checked.
    /// </summary>
    /// <param name="sender">
    /// The reference to the object raising the event.
    /// </param>
    /// <param name="e">
    /// An <see cref="EventArgs"/> event arguments instance containing the event data.
    /// </param>
    private void HandleViewMenuErrorListClicked(object? sender, EventArgs e)
    {
        _queries.ActiveQuery?.ShowMessages();
    }


    // Window Menu
    #endregion

    #region Window Menu

    /// <summary>
    /// Handles the event when the Window Menu -> Cascade menu item is checked.
    /// </summary>
    /// <param name="sender">
    /// The reference to the object raising the event.
    /// </param>
    /// <param name="e">
    /// An <see cref="EventArgs"/> event arguments instance containing the event data.
    /// </param>
    private void HandleWindowMenuCascadeClicked(object? sender, EventArgs e)
    {
        LayoutMdi(MdiLayout.Cascade);
    }

    /// <summary>
    /// Handles the event when the Window Menu -> Tile Horizontal menu item is checked.
    /// </summary>
    /// <param name="sender">
    /// The reference to the object raising the event.
    /// </param>
    /// <param name="e">
    /// An <see cref="EventArgs"/> event arguments instance containing the event data.
    /// </param>
    private void HandleWindowMenuTileHorizontalClicked(object? sender, EventArgs e)
    {
        LayoutMdi(MdiLayout.TileHorizontal);
    }

    /// <summary>
    /// Handles the event when the Window Menu -> Tile Vertical menu item is checked.
    /// </summary>
    /// <param name="sender">
    /// The reference to the object raising the event.
    /// </param>
    /// <param name="e">
    /// An <see cref="EventArgs"/> event arguments instance containing the event data.
    /// </param>
    private void HandleWindowMenuTileVerticalClicked(object? sender, EventArgs e)
    {
        LayoutMdi(MdiLayout.TileVertical);
    }

    /// <summary>
    /// Handles the event when the Window Menu -> Close All menu item is checked.
    /// </summary>
    /// <param name="sender">
    /// The reference to the object raising the event.
    /// </param>
    /// <param name="e">
    /// An <see cref="EventArgs"/> event arguments instance containing the event data.
    /// </param>
    private void HandleWindowMenuCloseAllClicked(object? sender, EventArgs e)
    {
        SetPreLoadState();

        _queries.CloseAll();
        SetPostLoadState();
        SetState();
    }
    #endregion

    #region Help Menu

    /// <summary>
    /// Handles the event when the Help Menu -> Provident Foundations menu item is checked.
    /// </summary>
    /// <param name="sender">
    /// The reference to the object raising the event.
    /// </param>
    /// <param name="e">
    /// An <see cref="EventArgs"/> event arguments instance containing the event data.
    /// </param>
    private void HandleHelpMenuProvidentFoundationsClicked(object? sender, EventArgs e)
    {
        SetPreLoadState();
        OpenProjectPage();
        SetState();
        SetPostLoadState();
    }

    /// <summary>
    /// Handles the event when the Help menu -> SQL Reference menu item is checked.
    /// </summary>
    /// <param name="sender">
    /// The reference to the object raising the event.
    /// </param>
    /// <param name="e">
    /// An <see cref="EventArgs"/> event arguments instance containing the event data.
    /// </param>
    private void HandleHelpMenuSqlReferenceClicked(object? sender, EventArgs e)
    {
        SetPreLoadState();
        OpenSqlReference();
        SetState();
        SetPostLoadState();
    }

    /// <summary>
    /// Handles the event when the Help menu -> About menu item is checked.
    /// </summary>
    /// <param name="sender">
    /// The reference to the object raising the event.
    /// </param>
    /// <param name="e">
    /// An <see cref="EventArgs"/> event arguments instance containing the event data.
    /// </param>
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

    #region Object Explorer
    /// <summary>
    /// Handles the event when a New Table menu item is clicked: opens the table designer for a new table.
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private void HandleCreateTableClicked(object? sender, EventArgs e)
    {
        SetPreLoadState();

        ExplorerPanel.BringToFront();
        ExplorerSplitter.BringToFront();

        _designers.NewTable();

        ExplorerPanel.BringToFront();
        ExplorerSplitter.BringToFront();
        SetPostLoadState();
        SetState();
    }

    private void HandleScriptTableRequested(object? sender, Events.TableEventArgs e)
    {
        string? script = CreateTableScript(e.Table?.TableName);
        if (script is not null)
        {
            _queries.NewQuery(script);
        }
    }

    private void ScriptSelectedTable(QueryDocumentDialog query)
    {
        string? script = CreateTableScript(ObjectExplorer.SelectedTable);
        if (script is not null)
        {
            query.InsertSql(script);
        }
    }

    private string? CreateTableScript(string? tableName)
    {
        if (tableName is null)
        {
            ShowError("Create Table Script", "Select a table in the Object Explorer first.");
            return null;
        }
        if (_dbManager?.Database is not { } database)
        {
            ShowError("Create Table Script", "Open a database first.");
            return null;
        }
        try
        {
            return TableScriptGenerator.Generate(database, tableName);
        }
        catch (Exception ex) when (ex is InvalidOperationException or NotSupportedException or ArgumentException)
        {
            ShowError("Create Table Script", ex.Message);
            return null;
        }
    }

    /// <summary>
    /// Handles the event when a Design Table item is clicked in the object explorer.
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private void HandleDesignTableClicked(object? sender, EventArgs e) =>
        _designers.Design((e as Events.TableEventArgs)?.Table?.TableName ?? ObjectExplorer.SelectedTable);

    /// <summary>
    /// Handles the event when the Database -> Design Table menu item is clicked.
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private void HandleDesignTableMenuClicked(object? sender, EventArgs e)
    {
        if (ObjectExplorer.SelectedTable is not { } table)
        {
            ShowError("Design Table", "Select a table in the Object Explorer first.");
            return;
        }

        _designers.Design(table);
    }

    /// <summary>
    /// Handles the event when the Database menu opens.
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private void HandleDatabaseMenuOpening(object? sender, EventArgs e)
    {
        bool hasTable = ObjectExplorer.SelectedTable is not null;
        DatabaseMenuDesignTable.Enabled = hasTable;
        DatabaseMenuEditRows.Enabled = hasTable;
    }

    /// <summary>
    /// Handles the event when a select rows context menu item is clicked in the object explorer.
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private void HandleSelectRowsClicked(object? sender, EventArgs e) =>
        _tableData.Open((e as Events.TableEventArgs)?.Table?.TableName ?? ObjectExplorer.SelectedTable, false);

    /// <summary>
    /// Handles the event when a select top rows context menu item is clicked in the object explorer.
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private void HandleSelectTopRowsClicked(object? sender, EventArgs e) =>
        _tableData.Open((e as Events.TableEventArgs)?.Table?.TableName ?? ObjectExplorer.SelectedTable, false);

    /// <summary>
    /// Handles the event when an Edit rows context menu item is clicked in the object explorer.
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private void HandleEditRowsClicked(object? sender, EventArgs e) =>
        _tableData.Open((e as Events.TableEventArgs)?.Table?.TableName ?? ObjectExplorer.SelectedTable, true);

    /// <summary>
    /// Handles the event when the Database -> Edit Rows menu item is clicked.
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private void HandleEditRowsMenuClicked(object? sender, EventArgs e)
    {
        if (ObjectExplorer.SelectedTable is not { } table)
        {
            ShowError("Edit Rows", "Select a table in the Object Explorer first.");
            return;
        }

        _tableData.Open(table, true);
    }

    #endregion

    /// <summary>
    /// Handles the event when an Execute Query menu item or button is clicked.
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private void HandleExecuteQueryClicked(object? sender, EventArgs e)
    {
        _queries?.ExecuteActiveQuery();
        SetState();
    }

    private void HandleParseQueryClicked(object? sender, EventArgs e)
    {
        _queries.ActiveQuery?.ParseQuery();
        SetState();
    }
    /// <summary>
    /// Handles the event when the diagnostic timer interval occurs.
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private void HandleDiagnosticsTimerClick(object? sender, EventArgs e)
    {
        if (!_queries.IsExecuting && _dbManager?.Database?.LastCheckpointException is not null)
        {
            MainStatusLabel.Text = "Checkpoint failure recorded - see Database > Last Checkpoint Error.";
        }
    }

    /// <summary>
    /// Handles the event when the explorer details window is closed.
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private void HandleExplorerDetailsClosed(object? sender, EventArgs e)
    {
        if (_detailsDialog is not null)
        {
            _detailsDialog.FormClosed -= HandleExplorerDetailsClosed;
            _detailsDialog.Close();
            _detailsDialog.Dispose();
        }
        _detailsDialog = null;
    }
    #endregion

    #region Private Methods / Functions
    /// <summary>
    /// Creates the diagnostics timer used on the dialog.
    /// </summary>
    private void CreateDiagnosticsTimer()
    {
        ContinueInMainThread(() =>
        {
            try
            {
                _diagnosticTimer = new System.Windows.Forms.Timer(components) { Interval = 2000, Enabled = true };
                _diagnosticTimer.Tick += HandleDiagnosticsTimerClick;
            }
            catch (Exception ex)
            {

            }
        });
    }

    /// <summary>
    /// Updates the object explorer state and optionally, the details window.
    /// </summary>
    private void UpdateWorkspace()
    {
        try
        {
            ObjectExplorer.SetDatabase(_dbManager?.Database);
            _detailsDialog?.UpdateItems();
        }
        catch (Exception ex)
        {
            ShowError(
                Resources.ApplicationTitle,
                Resources.ErrorCantRefreshDetails + ": " + ex.Message);
        }
    }

    /// <summary>
    /// Refreshes the contents of the object explorer from the database and updates the object explorer state and optionally, the details window.
    /// </summary>
    private void RefreshExplorer()
    {
        if (_dbManager?.Database is null)
        {
            ObjectExplorer.SetDatabase(null);
            return;
        }

        try
        {
            ObjectExplorer.RefreshDatabaseTree();
            _detailsDialog?.UpdateItems();
        }
        catch (Exception ex)
        {
            ShowError(
                Resources.ApplicationTitle,
                Resources.ErrorCantRefreshDetails + ": " + ex.Message);
        }
    }

    /// <summary>
    /// Shows or hides the object explorer.
    /// </summary>
    /// <param name="visible">
    /// <b>true</b> if the explorer is to be visible; otherwise, <b>false</b>.
    /// </param>
    private void ShowExplorer(bool visible)
    {
        if (_dbManager is null || !_dbManager.IsOpen)
        {
            ObjectExplorer.Visible = false;
        }
        else
        {
            SetDisplayState();
            ObjectExplorer.Visible = visible;
            if (visible)
            {
                ObjectExplorer.DatabaseTree.Focus();
            }
        }
    }
    private void ShowCheckpointError()
    {
        Exception? error = _dbManager?.Database?.LastCheckpointException;
        MessageBox.Show(this, error is null ? "No checkpoint failure has been recorded." :
            $"Most recent checkpoint failure (retained even after a later success):\n\n{error}",
            "Checkpoint diagnostics", MessageBoxButtons.OK, error is null ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
    }
    private void Backup()
    {
        if (_dbManager?.Database is null)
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
            _dbManager?.Database.Backup(dialog.FileName);
            MainStatusLabel.Text = $"Backup saved: {dialog.FileName}";
        }
        catch (Exception ex)
        {
            ShowError("NetDB Management Studio", $"Backup failed.\n\n{ex.Message}");
        }
    }
    private bool AskToCloseCurrentDatabase()
    {
        bool canClose = GetUserConfirmation(
                "Close Existing Database?",
                "A database is already open. Do you want to close it?");
        return canClose;
    }

    /// <summary>
    /// Determines if queries are busy executing, and if so, reminds the user.
    /// </summary>
    /// <returns>
    /// <b>true</b> if no queries are executing and other processes may continue; otherwise, <b>false</b>.
    /// </returns>
    private bool CheckIfQueriesExecuting()
    {
        bool canContinue = true;
        if (_queries.IsExecuting)
        {
            ShowError(Resources.ApplicationTitle, Resources.ErrorWaitForQueriesToFinish);
            SetPostLoadState();
            SetState();
            canContinue = false;
        }
        return canContinue;
    }
    private void OpenSqlReference()
    {
        string indexFile = Path.Combine(AppContext.BaseDirectory, SqlReferenceFolder, "index.html");
        if (!File.Exists(indexFile))
        {
            ShowError("NetDB Management Studio", $"The SQL Reference was not found at:\n\n{indexFile}");
            return;
        }

        try
        {
            Process.Start(
                new ProcessStartInfo(indexFile)
                {
                    UseShellExecute = true
                });
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            ShowError("NetDB Management Studio", $"Could not open the SQL Reference.\n\n{ex.Message}");
        }
    }

    private void OpenProjectPage()
    {
        try
        {
            Process.Start(
                new ProcessStartInfo(PfUrl)
                {
                    UseShellExecute = true
                });
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            ShowError("NetDB Management Studio", $"Could not open the project page.\n\n{ex.Message}");
        }
    }
    #endregion 

    #region Private Asynchronous Execution Methods / Functions
    /// <summary>
    /// Performs the process of creating and opening a new database file.
    /// </summary>
    /// <param name="fileName">
    /// A string containing the path and name of the new file.
    /// </param>
    private async Task PerformNewDbCreationAsync(string fileName)
    {
        // Can't create a new DB if the db file or its log file already exists.
        if (File.Exists(fileName))
        {
            ShowError(Resources.ApplicationTitle, Resources.ErrorFileAlreadyExists);
        }
        else if (File.Exists(fileName + ".log"))
        {
            ShowError(Resources.ApplicationTitle, Resources.ErrorLogAlreadyExists);
        }
        else if (_dbManager is not null)
        {
            if (!_queries.CloseAll())
            {
                ShowError(Resources.ApplicationTitle, Resources.ErrorCantCloseQuery);
                ContinueInMainThread(() =>
                {
                    UpdateWorkspace();
                    SetPostLoadState();
                    SetState();
                });
                return;
            }

            OperationResult result = await _dbManager.CreateNewDatabaseAsync(fileName);
            if (!result.Success)
            {
                ShowError(Resources.ApplicationTitle, $"Could not create the database.\n\n{result.Message}");
            }
            else
            {
                _explorerVisible = true;
                ContinueInMainThread(() => RecordRecentDatabase(fileName));
            }
        }

        ContinueInMainThread(() =>
        {
            UpdateWorkspace();
            SetPostLoadState();
            SetState();
        });
    }

    internal async Task OpenStartupDatabaseAsync(string path)
    {
        if (!File.Exists(path))
        {
            ShowError(Resources.ApplicationTitle, $"The database file does not exist or cannot be accessed.\n\n{path}");
            return;
        }

        SetPreLoadState();
        try
        {
            await PerformOpenDatabaseAsync(path);
        }
        catch
        {
            SetPostLoadState();
            SetState();
            throw;
        }
    }

    /// <summary>
    /// Performs the process of opening a database file.
    /// </summary>
    /// <param name="pathAndFileName">
    /// A string containing the path and name of the file.
    /// </param>
    private async Task PerformOpenDatabaseAsync(string pathAndFileName)
    {
        if (_dbManager is not null)
        {
            if (!_queries.CloseAll())
            {
                ShowError(Resources.ApplicationTitle, Resources.ErrorCantCloseQuery);
                ContinueInMainThread(() =>
                {
                    UpdateWorkspace();
                    SetPostLoadState();
                    SetState();
                });
                return;
            }

            OperationResult result = await _dbManager.OpenDatabaseAsync(pathAndFileName);
            if (!result.Success)
            {
                ShowError(Resources.ApplicationTitle, $"Could not open the database.\n\n{result.Message}");
            }
            else
            {
                ContinueInMainThread(() => RecordRecentDatabase(pathAndFileName));
                if (!string.IsNullOrEmpty(result.Message))
                {
                    ShowError(Resources.RecoveryNotice, result.Message);
                }
                else
                {
                    _explorerVisible = true;
                }
            }
        }

        ContinueInMainThread(() =>
        {
            UpdateWorkspace();
            SetPostLoadState();
            SetState();
        });
    }

    /// <summary>
    /// Performs the process of closing a database file.
    /// </summary>
    private async Task PerformCloseDatabaseAsync()
    {
        bool closed = false;
        if (!_queries.CloseAll())
        {
            ShowError(Resources.ApplicationTitle, Resources.ErrorCantCloseQuery);
        }
        else if (_dbManager is not null)
        {
            OperationResult result = await _dbManager.CloseDatabaseAsync();
            closed = !_dbManager.IsOpen;
            if (!result.Success)
            {
                ShowError(Resources.ApplicationTitle,
                    "The database closed, but its final save could not be confirmed. Reopen it to recover from the change log.\n\n" + result.Message);
            }
        }

        ContinueInMainThread(() =>
        {
            if (closed)
            {
                _explorerVisible = false;
            }
            UpdateWorkspace();
            SetPostLoadState();
            SetState();
        });

    }

    /// <summary>
    /// Performs the process of checkpointing (writing) the database to a local file.
    /// </summary>
    private async Task PerformCheckpointAsync()
    {
        bool success = false;
        string? saveError = null;

        if (_dbManager?.Database?.FileName is null)
        {
            ShowError(Resources.ApplicationTitle, Resources.ErrorNoFile);
        }
        else
        {
            try
            {
                await _dbManager?.Database.CheckpointAsync();
                success = true;
            }
            catch (Exception ex)
            {
                success = false;
                saveError = ex.Message;
            }

            ContinueInMainThread(() =>
            {
                if (success)
                {
                    MainStatusLabel.Text = Resources.SucessCheckpoint;
                }
                else
                {
                    ShowError(Resources.ApplicationTitle,
                        $"{Resources.ErrorCheckpointFailed}\n\n{saveError}");
                }
            });
        }
        ContinueInMainThread(() =>
        {
            UpdateWorkspace();
            SetPostLoadState();
            SetState();
        });
    }

    /// <summary>
    /// Performs the process of checkpointing, closing, and reloading the database file.
    /// </summary>
    private async Task PerformReloadDatabaseAsync()
    {
        if (_dbManager is not null && _dbManager.IsOpen)
        {
            string? fileName = _dbManager.DatabaseFileName;
            OperationResult closeResult = await _dbManager.CloseDatabaseAsync();
            if (!closeResult.Success)
            {
                ShowError(Resources.ApplicationTitle,
                    "The database could not be confirmed saved before reload. It has been closed; reopen it to recover from its change log.\n\n" + closeResult.Message);
            }
            else if (fileName is not null)
            {
                OperationResult result = await _dbManager.OpenDatabaseAsync(fileName);
                if (!result.Success)
                {
                    ShowError(Resources.ApplicationTitle,
                        $"{Resources.ErrorReloadingDatabase}\n\n{result.Message}");
                }
                else if (!string.IsNullOrEmpty(result.Message))
                {
                    ShowError(Resources.RecoveryNotice, result.Message);
                }
            }
        }

        ContinueInMainThread(() =>
        {

            UpdateWorkspace();
            SetPostLoadState();
            SetState();
        });
    }
    #endregion

    public void ExecuteInMainThread(Action target)
    {
        ContinueInMainThread(target);
    }
}
