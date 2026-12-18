using NetDb.Management.Studio.MainUI;
using Provident.Foundations.NetDb;

namespace NetDb.Management.Studio.TableDesigner;

/// <summary>
/// Opens the table designer documents hosted by the main window, one for each table.
/// </summary>
internal sealed class TableDesignerManager
{
    #region Private Member Declarations
    private readonly MainDialog _owner;
    private readonly Func<Database?> _getDatabase;
    private readonly Action _refreshExplorer;
    private readonly Action _updateDisplayState;
    private readonly Action<string, string> _showError;
    #endregion

    #region Constructor / Dispose Methods
    /// <summary>
    /// Initializes a new manager.
    /// </summary>
    /// <param name="owner">The main window that hosts the designers.</param>
    /// <param name="getDatabase">Gets the open database, or null.</param>
    /// <param name="refreshExplorer">Refreshes the object explorer after a table is saved.</param>
    /// <param name="updateDisplayState">Updates the main window's menus after a designer opens.</param>
    /// <param name="showError">Shows an error message, given a title and the message.</param>
    public TableDesignerManager(MainDialog owner, Func<Database?> getDatabase, Action refreshExplorer, Action updateDisplayState,
        Action<string, string> showError)
    {
        _owner = owner;
        _getDatabase = getDatabase;
        _refreshExplorer = refreshExplorer;
        _updateDisplayState = updateDisplayState;
        _showError = showError;
    }
    #endregion

    #region Public Properties
    /// <summary>
    /// Gets the open designers.
    /// </summary>
    public IEnumerable<TableDesignerDialog> Designers => _owner.MdiChildren.OfType<TableDesignerDialog>();
    #endregion

    #region Public Methods / Functions
    /// <summary>
    /// Opens a designer for a table that does not exist yet.
    /// </summary>
    public void NewTable()
    {
        if (_getDatabase() is not { } database)
        {
            return;
        }

        HashSet<string> taken = new(database.TableNames, StringComparer.OrdinalIgnoreCase);
        taken.UnionWith(Designers.Where(d => d.SavedName is null).Select(d => d.DocumentName));
        int number = 1;
        while (taken.Contains("NewTable" + number.ToString(System.Globalization.CultureInfo.InvariantCulture)))
        {
            number++;
        }

        Open(database, TableDesignLoader.CreateNew("NewTable" + number.ToString(System.Globalization.CultureInfo.InvariantCulture)));
    }

    /// <summary>
    /// Opens a designer for a table, or shows the one that is already open.
    /// </summary>
    /// <param name="tableName">The table's name.</param>
    public void Design(string? tableName)
    {
        if (_getDatabase() is not { } database || string.IsNullOrEmpty(tableName))
        {
            return;
        }

        TableDesignerDialog? existing = Designers.FirstOrDefault(d => string.Equals(d.SavedName, tableName, StringComparison.OrdinalIgnoreCase));
        if (existing is not null)
        {
            if (existing.WindowState == FormWindowState.Minimized)
            {
                existing.WindowState = FormWindowState.Normal;
            }

            existing.Activate();
            return;
        }

        try
        {
            Open(database, TableDesignLoader.Load(database, tableName));
        }
        catch (Exception ex) when (ex is InvalidOperationException or NotSupportedException or KeyNotFoundException or ArgumentException)
        {
            _showError("Table Designer", $"The table '{tableName}' cannot be opened in the designer.\n\n{ex.Message}");
        }
    }
    #endregion

    #region Private Methods / Functions
    private void Open(Database database, TableDesign design)
    {
        var designer = new TableDesignerDialog(database, design, _refreshExplorer) { MdiParent = _owner };
        designer.WindowState = FormWindowState.Maximized;
        designer.Show();
        _updateDisplayState();
        designer.Activate();
    }
    #endregion
}
