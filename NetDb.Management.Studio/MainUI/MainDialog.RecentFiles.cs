using NetDb.Management.Studio.Properties;

namespace NetDb.Management.Studio.MainUI;

public partial class MainDialog
{
    private RecentFileList _recentDatabases = null!;
    private RecentFileList _recentSql = null!;
    private ToolStripMenuItem _recentDatabasesMenu = null!;
    private ToolStripMenuItem _recentSqlMenu = null!;
    private bool _canSaveRecentDatabases = true;
    private bool _canSaveRecentSql = true;

    private void InitializeRecentFiles(string directory)
    {
        _recentDatabases = new RecentFileList(Path.Combine(directory, "recent-databases.dat"));
        _recentSql = new RecentFileList(Path.Combine(directory, "recent-sql.dat"));
        _canSaveRecentDatabases = LoadRecentFiles(_recentDatabases);
        _canSaveRecentSql = LoadRecentFiles(_recentSql);

        _recentDatabasesMenu = new ToolStripMenuItem("Recent Databases") { Name = "RecentDatabasesMenu" };
        _recentSqlMenu = new ToolStripMenuItem("Recent SQL Files") { Name = "RecentSqlMenu" };
        _recentDatabasesMenu.DropDownOpening += (_, _) => PopulateRecentMenu(_recentDatabasesMenu, _recentDatabases, true);
        _recentSqlMenu.DropDownOpening += (_, _) => PopulateRecentMenu(_recentSqlMenu, _recentSql, false);
        int index = FileMenu.DropDownItems.IndexOf(FileMenuQueryIoDiv);
        FileMenu.DropDownItems.Insert(index, new ToolStripSeparator { Name = "RecentDatabasesDiv" });
        FileMenu.DropDownItems.Insert(index + 1, _recentDatabasesMenu);
        FileMenu.DropDownItems.Insert(index + 2, _recentSqlMenu);
        _recentDatabasesMenu.Enabled = _recentDatabases.Paths.Count > 0;
        _recentSqlMenu.Enabled = false;
    }

    private bool LoadRecentFiles(RecentFileList list)
    {
        try
        {
            list.Load();
            return true;
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException)
        {
            ShowError(Resources.ApplicationTitle, $"Could not load a recent file list. The existing list will not be overwritten.\n\n{ex.Message}");
            return false;
        }
    }

    private void RecordRecentDatabase(string path) => RecordRecentFile(_recentDatabases, path, _canSaveRecentDatabases);
    private void RecordRecentSql(string path) => RecordRecentFile(_recentSql, path, _canSaveRecentSql);

    private void RecordRecentFile(RecentFileList list, string path, bool canSave)
    {
        try
        {
            list.Add(path);
            if (canSave)
            {
                list.Save();
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            ShowError(Resources.ApplicationTitle, $"The file was opened or saved, but the recent file list could not be updated.\n\n{ex.Message}");
        }
        UpdateRecentMenuState(_dbManager?.IsOpen == true && !_queries.IsExecuting, _queries.IsExecuting);
    }

    private void UpdateRecentMenuState(bool databaseAvailable, bool executing)
    {
        _recentDatabasesMenu.Enabled = !executing && _recentDatabases.Paths.Count > 0;
        _recentSqlMenu.Visible = _dbManager?.IsOpen == true;
        _recentSqlMenu.Enabled = databaseAvailable && _recentSql.Paths.Count > 0;
    }

    private void PopulateRecentMenu(ToolStripMenuItem menu, RecentFileList list, bool database)
    {
        while (menu.DropDownItems.Count > 0)
        {
            ToolStripItem item = menu.DropDownItems[0];
            menu.DropDownItems.RemoveAt(0);
            item.Dispose();
        }

        foreach (string path in list.Paths)
        {
            var item = new ToolStripMenuItem(path.Replace("&", "&&")) { Tag = path, ToolTipText = path };
            item.Click += database ? HandleRecentDatabaseClicked : HandleRecentSqlClicked;
            menu.DropDownItems.Add(item);
        }
    }

    private bool RecentFileIsAvailable(string path, RecentFileList list, bool canSave)
    {
        if (File.Exists(path))
        {
            return true;
        }

        if (MessageBox.Show(this, $"The file does not exist or cannot be accessed:\n\n{path}\n\nRemove it from the recent list?",
            Resources.ApplicationTitle, MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
        {
            list.Remove(path);
            try
            {
                if (canSave)
                {
                    list.Save();
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                ShowError(Resources.ApplicationTitle, $"Could not update the recent file list.\n\n{ex.Message}");
            }
            UpdateRecentMenuState(_dbManager?.IsOpen == true && !_queries.IsExecuting, _queries.IsExecuting);
        }
        return false;
    }

    private async void HandleRecentDatabaseClicked(object? sender, EventArgs e)
    {
        if (sender is not ToolStripMenuItem { Tag: string path } ||
            !RecentFileIsAvailable(path, _recentDatabases, _canSaveRecentDatabases))
        {
            return;
        }

        if (!CheckIfQueriesExecuting())
        {
            ShowError(Resources.ApplicationTitle, Resources.ErrorWaitForQueriesToFinish);
            return;
        }
        SetPreLoadState();
        try
        {
            await PerformOpenDatabaseAsync(path);
        }
        catch (Exception ex)
        {
            ShowError(Resources.ApplicationTitle, $"Could not open the database.\n\n{ex.Message}");
            SetPostLoadState();
            SetState();
        }
    }

    private void HandleRecentSqlClicked(object? sender, EventArgs e)
    {
        if (sender is not ToolStripMenuItem { Tag: string path } ||
            !RecentFileIsAvailable(path, _recentSql, _canSaveRecentSql))
        {
            return;
        }

        SetPreLoadState();
        try
        {
            _queries.OpenSqlFile(path);
        }
        finally
        {
            UpdateWorkspace();
            SetPostLoadState();
            SetState();
        }
    }
}
