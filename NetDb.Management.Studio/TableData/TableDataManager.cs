using NetDb.Management.Studio.MainUI;
using Provident.Foundations.NetDb;

namespace NetDb.Management.Studio.TableData;

/// <summary>
/// Opens the table data grids hosted by the main window, one for each table.
/// </summary>
internal sealed class TableDataManager
{
    #region Public Constants
    /// <summary>
    /// The number of rows shown unless the user chooses another limit.
    /// </summary>
    public const int DefaultLimit = 1000;
    #endregion

    #region Private Member Declarations
    private readonly MainDialog _owner;
    private readonly Func<Database?> _getDatabase;
    private readonly Action _updateDisplayState;
    private readonly Action<string, string> _showError;
    #endregion

    #region Constructor / Dispose Methods
    /// <summary>
    /// Initializes a new manager.
    /// </summary>
    /// <param name="owner">The main window that hosts the grids.</param>
    /// <param name="getDatabase">Gets the open database, or null.</param>
    /// <param name="updateDisplayState">Updates the main window's menus after a grid opens or changes.</param>
    /// <param name="showError">Shows an error message, given a title and the message.</param>
    public TableDataManager(MainDialog owner, Func<Database?> getDatabase, Action updateDisplayState, Action<string, string> showError)
    {
        _owner = owner;
        _getDatabase = getDatabase;
        _updateDisplayState = updateDisplayState;
        _showError = showError;
    }
    #endregion

    #region Public Properties
    /// <summary>
    /// Gets the open data grids.
    /// </summary>
    public IEnumerable<TableDataDialog> Grids => _owner.MdiChildren.OfType<TableDataDialog>();
    #endregion

    #region Public Methods / Functions
    /// <summary>
    /// Opens the rows of a table, or shows the grid that is already open.
    /// </summary>
    /// <param name="tableName">The table's name.</param>
    /// <param name="edit">True to turn editing on.</param>
    /// <param name="limit">The most rows to show.</param>
    public void Open(string? tableName, bool edit, int limit = DefaultLimit)
    {
        if (_getDatabase() is not { } database || string.IsNullOrEmpty(tableName))
        {
            return;
        }

        TableDataDialog? existing = Grids.FirstOrDefault(g => string.Equals(g.TableName, tableName, StringComparison.OrdinalIgnoreCase));
        if (existing is not null)
        {
            if (existing.WindowState == FormWindowState.Minimized)
            {
                existing.WindowState = FormWindowState.Normal;
            }

            existing.Activate();
            if (edit && !existing.IsEditing)
            {
                existing.SetEditing(true);
            }

            return;
        }

        try
        {
            var grid = new TableDataDialog(database, tableName, edit, limit) { MdiParent = _owner };
            grid.StateChanged += (_, _) => _updateDisplayState();
            grid.Show();
            _updateDisplayState();
            grid.Activate();
        }
        catch (Exception ex) when (ex is InvalidOperationException or NotSupportedException or KeyNotFoundException or ArgumentException)
        {
            _showError("Table Data", $"The rows of the table '{tableName}' cannot be shown.\n\n{ex.Message}");
        }
    }
    #endregion
}
