using System.Diagnostics;

namespace NetDb.Management.Studio;

public partial class MainDialog
{
    private readonly List<Action> _commandUnsubscribers = new();
    private bool _explorerVisible = true;
    private ExplorerDetailsWindow? _explorerDetails;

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
        Bind(FileMenuNewQuery, () => NewQuery());
        Bind(NewQueryButton, () => NewQuery());
        Bind(FileMenuOpenQueryFile, OpenSqlFile);
        Bind(FileMenuSaveQuery, () => ActiveQuery()?.Save(false));
        Bind(SaveButton, () => ActiveQuery()?.Save(false));
        Bind(FileMenuSaveQueryAs, () => ActiveQuery()?.Save(true));
        Bind(FileMenuSaveAll, SaveAll);
        Bind(SaveAllButton, SaveAll);
        Bind(ExecuteButton, ExecuteActiveQuery);
        Bind(FileMenuExit, Close);
        Bind(DatabaseMenuCreateTableScript, CreateTableScript);
        Bind(DatabaseMenuRefreshExplorer, RefreshExplorer);
        Bind(DatabaseMenuLastCheckpointError, ShowCheckpointError);
        Bind(DatabaseMenuBackup, Backup);
        Bind(ViewMenuObjectExplorer, () => ShowExplorer(!_explorerVisible));
        Bind(ViewMenuObjectExplorerDetails, ShowExplorerDetails);
        Bind(ViewMenuOutput, () => ActiveQuery()?.ShowMessages());
        Bind(ViewMenuErrorList, () => ActiveQuery()?.ShowMessages());
        Bind(WindowMenuCascade, () => LayoutMdi(MdiLayout.Cascade));
        Bind(WindowMenuTileHorizontal, () => LayoutMdi(MdiLayout.TileHorizontal));
        Bind(WindowMenuTileVertical, () => LayoutMdi(MdiLayout.TileVertical));
        Bind(WindowMenuCloseAll, () => CloseDocuments());
        Bind(HelpMenuAbout, () => MessageBox.Show(this, "NetDb Management Studio\nA local NetDb database and query explorer.", "About", MessageBoxButtons.OK, MessageBoxIcon.Information));
        Bind(HelpMenuProvidentFoundations, OpenProjectPage);

        EventHandler newQuery = (_, _) => NewQuery();
        EventHandler createTable = (_, _) => CreateTableScript();
        EventHandler selectRows = (_, _) => SelectTable();
        EventHandler refresh = (_, _) => RefreshExplorer();
        EventHandler closeExplorer = (_, _) => ShowExplorer(false);
        EventHandler activation = (_, _) => SetDisplayState();
        ObjectExplorer.NewQueryRequested += newQuery;
        ObjectExplorer.CreateTableRequested += createTable;
        ObjectExplorer.SelectRowsRequested += selectRows;
        ObjectExplorer.RefreshRequested += refresh;
        ObjectExplorer.CloseRequested += closeExplorer;
        MdiChildActivate += activation;
        _commandUnsubscribers.Add(() =>
        {
            ObjectExplorer.NewQueryRequested -= newQuery;
            ObjectExplorer.CreateTableRequested -= createTable;
            ObjectExplorer.SelectRowsRequested -= selectRows;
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
            try { action(); }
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
        bool available = open && !_executing;
        bool hasQuery = ActiveQuery() is not null;
        bool hasDocuments = MdiChildren.Length > 0;
        bool dirty = MdiChildren.OfType<QueryDocument>().Any(query => query.IsDirty);

        ExplorerPanel.Visible = _explorerVisible;
        ExplorerSplitter.Visible = _explorerVisible;
        ViewMenu.Visible = true;
        ViewMenuObjectExplorer.Checked = _explorerVisible;
        ViewMenuObjectExplorerDetails.Enabled = open;
        ViewMenuDiv.Visible = true;
        ViewMenuOutput.Visible = true;
        ViewMenuErrorList.Visible = true;
        ViewMenuOutput.Enabled = hasQuery;
        ViewMenuErrorList.Enabled = ActiveQuery()?.HasError == true;
        DatabaseMenu.Visible = true;
        DatabaseMenu.Enabled = available;

        FileMenuCloseDb.Visible = FileMenuCheckpoint.Visible = FileMenuReload.Visible = true;
        FileMenuDbIoDiv.Visible = FileMenuQueryIoDiv.Visible = true;
        FileMenuNewQuery.Visible = FileMenuOpenQueryFile.Visible = true;
        FileMenuSaveQuery.Visible = FileMenuSaveQueryAs.Visible = FileMenuSaveAll.Visible = true;
        FileMenuCreateNewDb.Enabled = FileMenuOpenDb.Enabled = !_executing;
        CreateNewDbButton.Enabled = OpenDbButton.Enabled = !_executing;
        FileMenuCloseDb.Enabled = available;
        FileMenuCheckpoint.Enabled = CheckpointButton.Enabled = available && _database?.FileName is not null;
        FileMenuReload.Enabled = ReloadDbButton.Enabled = available && _database?.FileName is not null;
        FileMenuNewQuery.Enabled = NewQueryButton.Enabled = available;
        FileMenuOpenQueryFile.Enabled = available;
        FileMenuSaveQuery.Enabled = FileMenuSaveQueryAs.Enabled = SaveButton.Enabled = hasQuery && !_executing;
        FileMenuSaveAll.Enabled = SaveAllButton.Enabled = dirty && !_executing;
        ExecuteButton.Enabled = hasQuery && available;
        WindowMenuCascade.Enabled = WindowMenuTileHorizontal.Enabled = WindowMenuTileVertical.Enabled = hasDocuments && !_executing;
        WindowMenuCloseAll.Enabled = hasDocuments && !_executing;
    }

    private void SaveAll()
    {
        foreach (QueryDocument query in MdiChildren.OfType<QueryDocument>())
        {
            if (query.IsDirty && !query.Save(false))
                break;
        }
    }

    private void ReloadDatabase()
    {
        string? path = _database?.FileName;
        if (_executing || path is null || !GetUserConfirmation("Reload Database?", "Close the current database and reopen it?"))
            return;
        if (!CloseDocuments())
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

    private void OpenProjectPage()
    {
        try
        {
            Process.Start(new ProcessStartInfo("https://github.com/gpburdell74/Provident-Foundations-Net-Db") { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            ShowError("NetDB Management Studio", $"Could not open the project page.\n\n{ex.Message}");
        }
    }
}
