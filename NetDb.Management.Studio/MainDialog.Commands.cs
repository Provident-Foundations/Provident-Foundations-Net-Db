using System.Diagnostics;

namespace NetDb.Management.Studio;

public partial class MainDialog
{
    #region Private Member Declarations
    private readonly List<Action> _commandUnsubscribers = new();
    private bool _explorerVisible = true;
    private ExplorerDetailsWindow? _explorerDetails;
    #endregion

    #region Private Methods / Functions
    private void AssignCommands()
    {
        Bind(FileMenuCreateNewDb, NewDatabase);
        Bind(CreateNewDbButton, NewDatabase);
        Bind(FileMenuOpenDb, ChooseDatabase);
        Bind(OpenDbButton, ChooseDatabase);
        Bind(FileMenuCloseDb, CloseDatabase);
        Bind(FileMenuCheckpoint, Checkpoint);
        Bind(CheckpointButton, Checkpoint);
        Bind(FileMenuReload, ReloadDatabase);
        Bind(ReloadDbButton, ReloadDatabase);
        Bind(FileMenuNewQuery, () => _queries.NewQuery());
        Bind(NewQueryButton, () => _queries.NewQuery());
        Bind(FileMenuOpenQueryFile, _queries.OpenSqlFile);
        Bind(FileMenuSaveQuery, () => _queries.ActiveQuery?.Save(false));
        Bind(SaveButton, () => _queries.ActiveQuery?.Save(false));
        Bind(FileMenuSaveQueryAs, () => _queries.ActiveQuery?.Save(true));
        Bind(FileMenuSaveAll, _queries.SaveAll);
        Bind(SaveAllButton, _queries.SaveAll);
        Bind(ExecuteButton, _queries.ExecuteActiveQuery);
        Bind(FileMenuExit, Close);
        Bind(DatabaseMenuCreateTableScript, CreateTableScript);
        Bind(DatabaseMenuRefreshExplorer, RefreshExplorer);
        Bind(DatabaseMenuLastCheckpointError, ShowCheckpointError);
        Bind(DatabaseMenuBackup, Backup);
        Bind(ViewMenuObjectExplorer, () => ShowExplorer(!_explorerVisible));
        Bind(ViewMenuObjectExplorerDetails, ShowExplorerDetails);
        Bind(ViewMenuOutput, () => _queries.ActiveQuery?.ShowMessages());
        Bind(ViewMenuErrorList, () => _queries.ActiveQuery?.ShowMessages());
        Bind(WindowMenuCascade, () => LayoutMdi(MdiLayout.Cascade));
        Bind(WindowMenuTileHorizontal, () => LayoutMdi(MdiLayout.TileHorizontal));
        Bind(WindowMenuTileVertical, () => LayoutMdi(MdiLayout.TileVertical));
        Bind(WindowMenuCloseAll, () => _queries.CloseAll());
        Bind(HelpMenuProvidentFoundations, OpenProjectPage);

        EventHandler newQuery = (_, _) => _queries.NewQuery();
        EventHandler createTable = (_, _) => CreateTableScript();
        EventHandler selectRows = (_, _) => SelectTable();
        Events.TableEventHandler selectTopRows = (_, e) => SelectTable(e.Table?.TableName, top: 1000);
        Events.TableEventHandler editRows = (_, _) => ShowError("Edit Rows", "Editing rows in a grid is not available. Use a SQL query to update the table.");
        Events.TableEventHandler scriptTable = (_, e) => ScriptCreateTable(e.Table?.TableName);
        EventHandler refresh = (_, _) => RefreshExplorer();
        EventHandler closeExplorer = (_, _) => ShowExplorer(false);
        EventHandler activation = (_, _) => SetDisplayState();
        ObjectExplorer.NewQueryRequested += newQuery;
        ObjectExplorer.CreateTableRequested += createTable;
        ObjectExplorer.SelectRowsRequested += selectRows;
        ObjectExplorer.SelectTopRowsRequested += selectTopRows;
        ObjectExplorer.EditRowsRequested += editRows;
        ObjectExplorer.ScriptTableRequested += scriptTable;
        ObjectExplorer.RefreshRequested += refresh;
        ObjectExplorer.CloseRequested += closeExplorer;
        MdiChildActivate += activation;
        _commandUnsubscribers.Add(() =>
        {
            ObjectExplorer.NewQueryRequested -= newQuery;
            ObjectExplorer.CreateTableRequested -= createTable;
            ObjectExplorer.SelectRowsRequested -= selectRows;
            ObjectExplorer.SelectTopRowsRequested -= selectTopRows;
            ObjectExplorer.EditRowsRequested -= editRows;
            ObjectExplorer.ScriptTableRequested -= scriptTable;
            ObjectExplorer.RefreshRequested -= refresh;
            ObjectExplorer.CloseRequested -= closeExplorer;
            MdiChildActivate -= activation;
        });

        CreateNewDbButton.ToolTipText = "Create database";
        OpenDbButton.ToolTipText = "Open database";
        CheckpointButton.ToolTipText = "Checkpoint";
        ReloadDbButton.ToolTipText = "Reload database";
        SaveButton.ToolTipText = "Save query";
        SaveAllButton.ToolTipText = "Save all queries";
    }

    private void Bind(ToolStripItem item, Action action)
    {
        EventHandler handler = (_, _) =>
        {
            try
            {
                action();
            }
            finally
            {
                if (!IsDisposed)
                    UpdateCommandState();
            }
        };
        item.Click += handler;
        _commandUnsubscribers.Add(() => item.Click -= handler);
    }

    private void RemoveCommands()
    {
        foreach (Action unsubscribe in _commandUnsubscribers)
            unsubscribe();
        _commandUnsubscribers.Clear();
    }

    private void UpdateCommandState()
    {
        bool open = _database is not null;
        bool executing = _queries.IsExecuting;
        bool available = open && !executing;
        bool hasQuery = _queries.ActiveQuery is not null;
        bool hasDocuments = _queries.HasDocuments;
        bool dirty = _queries.HasUnsavedQueries;

        ExplorerPanel.Visible = _explorerVisible;
        ExplorerSplitter.Visible = _explorerVisible;
        ViewMenu.Visible = true;
        ViewMenuObjectExplorer.Checked = _explorerVisible;
        ViewMenuObjectExplorerDetails.Enabled = open;
        ViewMenuDiv.Visible = true;
        ViewMenuOutput.Visible = true;
        ViewMenuErrorList.Visible = true;
        ViewMenuOutput.Enabled = hasQuery;
        ViewMenuErrorList.Enabled = _queries.ActiveQuery?.HasError == true;
        DatabaseMenu.Visible = true;
        DatabaseMenu.Enabled = available;

        FileMenuCloseDb.Visible = FileMenuCheckpoint.Visible = FileMenuReload.Visible = true;
        FileMenuDbIoDiv.Visible = FileMenuQueryIoDiv.Visible = true;
        FileMenuNewQuery.Visible = FileMenuOpenQueryFile.Visible = true;
        FileMenuSaveQuery.Visible = FileMenuSaveQueryAs.Visible = FileMenuSaveAll.Visible = true;
        FileMenuCreateNewDb.Enabled = FileMenuOpenDb.Enabled = !executing;
        CreateNewDbButton.Enabled = OpenDbButton.Enabled = !executing;
        FileMenuCloseDb.Enabled = available;
        FileMenuCheckpoint.Enabled = CheckpointButton.Enabled = available && _database?.FileName is not null;
        FileMenuReload.Enabled = ReloadDbButton.Enabled = available && _database?.FileName is not null;
        FileMenuNewQuery.Enabled = NewQueryButton.Enabled = available;
        FileMenuOpenQueryFile.Enabled = available;
        FileMenuSaveQuery.Enabled = FileMenuSaveQueryAs.Enabled = SaveButton.Enabled = hasQuery && !executing;
        FileMenuSaveAll.Enabled = SaveAllButton.Enabled = dirty && !executing;
        ExecuteButton.Enabled = hasQuery && available;
        WindowMenuCascade.Enabled = WindowMenuTileHorizontal.Enabled = WindowMenuTileVertical.Enabled = hasDocuments && !executing;
        WindowMenuCloseAll.Enabled = hasDocuments && !executing;
    }

    private void ReloadDatabase()
    {
        string? path = _database?.FileName;
        if (_queries.IsExecuting || path is null || !GetUserConfirmation("Reload Database?", "Close the current database and reopen it?"))
            return;
        if (!_queries.CloseAll())
            return;
        if (!ReleaseDatabase())
        {
            UpdateWorkspace();
            return;
        }
        UpdateWorkspace();
        OpenDatabase(path);
    }

    private void ShowExplorer(bool visible)
    {
        _explorerVisible = visible;
        SetDisplayState();
        if (visible)
            ObjectExplorer.DatabaseTree.Focus();
    }

    private void ShowExplorerDetails()
    {
        ShowExplorer(true);
        if (_explorerDetails is null || _explorerDetails.IsDisposed)
        {
            _explorerDetails = new ExplorerDetailsWindow(ObjectExplorer.DatabaseTree);
            _explorerDetails.FormClosed += (_, _) => _explorerDetails = null;
            _explorerDetails.Show(this);
        }
        else
        {
            _explorerDetails.UpdateItems();
            _explorerDetails.Activate();
        }
    }

    private const string PfUrl = "https://samjones.azurewebsites.net";
    private const string GitGHubUrl = "https://github.com/gpburdell74/Provident-Foundations-Net-Db";

    private void OpenProjectPage()
    {
        try
        {
            Process.Start(
                new ProcessStartInfo(PfUrl) 
                { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            ShowError("NetDB Management Studio", $"Could not open the project page.\n\n{ex.Message}");
        }
    }
    #endregion
}
