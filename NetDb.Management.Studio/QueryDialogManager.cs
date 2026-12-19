using NetDb.Management.Studio.MainUI;
using Provident.Foundations.Abstractions;
using Provident.Foundations.NetDb;

namespace NetDb.Management.Studio;

/// <summary>
/// Coordinates the query documents hosted by an MDI window and their execution.
/// </summary>
internal sealed class QueryDialogManager : DisposableObjectBase
{
    #region Private Member Declarations
    /// <summary>
    /// A reference to the parent dialog.
    /// </summary>
    private readonly MainDialog _owner;

    /// <summary>
    /// Pointer to the function used to get the reference to the database.
    /// </summary>
    private readonly Func<Database?> _getDatabase;
    private readonly Action _updateWorkspace;
    private readonly Action _refreshExplorer;
    private readonly Action _updateDisplayState;
    private readonly Action<string, string> _showError;
    private readonly Action<QueryDocumentDialog> _scriptTable;
    private readonly Action<string> _recordRecentFile;
    private CancellationTokenSource? _queryCancellation;
    private Task? _executionTask;
    private int _queryNumber;
    #endregion

    #region Constructor / Dispose Methods
    public QueryDialogManager(MainDialog owner, Func<Database?> getDatabaseFunctionPtr, Action updateWorkspacePtr,
        Action refreshExplorerPtr, Action updateDisplayStatePtr, Action<string, string> showErrorPtr,
        Action<QueryDocumentDialog> scriptTablePtr, Action<string> recordRecentFile)
    {
        _recordRecentFile = recordRecentFile;
        _owner = owner;
        _getDatabase = getDatabaseFunctionPtr;
        _updateWorkspace = updateWorkspacePtr;
        _refreshExplorer = refreshExplorerPtr;
        _updateDisplayState = updateDisplayStatePtr;
        _showError = showErrorPtr;
        _scriptTable = scriptTablePtr;
    }
    #endregion

    #region Public Properties
    public bool IsExecuting
    {
        get; private set;
    }
    public QueryDocumentDialog? ActiveQuery => _owner.ActiveMdiChild as QueryDocumentDialog;
    public bool HasDocuments => _owner.MdiChildren.Length > 0;
    public bool HasUnsavedQueries => _owner.MdiChildren.OfType<QueryDocumentDialog>().Any(query => query.IsDirty);
    #endregion

    #region Public Methosd / Functions
    public void NewQuery(string? sql = null, string? fileName = null)
    {
        if (_getDatabase() is null || IsExecuting)
        {
            return;
        }

        QueryDocumentDialog query = new QueryDocumentDialog(++_queryNumber, sql, fileName) { MdiParent = _owner };
        query.ExecuteRequested += HandleExecuteRequested;
        query.CancelRequested += HandleCancelRequested;
        query.DocumentStateChanged += HandleDocumentStateChanged;
        query.ScriptTableRequested += HandleScriptTableRequested;
        query.FileSaved += _recordRecentFile;
        query.Show();

    }

    public void OpenSqlFile()
    {
        using OpenFileDialog dialog = new OpenFileDialog { Filter = "SQL files (*.sql)|*.sql|All files (*.*)|*.*" };
        if (dialog.ShowDialog(_owner) == DialogResult.OK)
        {
            OpenSqlFile(dialog.FileName);
        }
    }

    public void OpenSqlFile(string path)
    {
        if (_getDatabase() is null || IsExecuting)
        {
            return;
        }

        try
        {
            string sql = File.ReadAllText(path);
            NewQuery(sql, path);
            _recordRecentFile(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _showError("NetDB Management Studio", $"Could not open the SQL file.\n\n{ex.Message}");
        }
    }

    public void SaveAll()
    {
        foreach (QueryDocumentDialog query in _owner.MdiChildren.OfType<QueryDocumentDialog>())
        {
            if (query.IsDirty && !query.Save(false))
            {
                break;
            }
        }
    }

    public bool CloseAll()
    {
        foreach (Form child in _owner.MdiChildren)
        {
            child.Close();
            if (!child.IsDisposed)
            {
                return false;
            }
        }
        return true;
    }

    public void ExecuteActiveQuery()
    {
        if (ActiveQuery is QueryDocumentDialog query)
        {
            ExecuteQuery(query);
        }
    }

    public async Task CancelAndWaitAsync()
    {
        Task? execution = _executionTask;
        if (execution is null)
        {
            return;
        }

        _queryCancellation?.Cancel();
        await execution;
    }
    #endregion

    #region Private Event Handlers
    private void HandleExecuteRequested(object? sender, EventArgs e)
    {
        if (sender is QueryDocumentDialog query)
        {
            ExecuteQuery(query);
        }
    }

    private void HandleCancelRequested(object? sender, EventArgs e) => _queryCancellation?.Cancel();

    private void HandleDocumentStateChanged(object? sender, EventArgs e) => _updateDisplayState();

    private void HandleScriptTableRequested(object? sender, EventArgs e)
    {
        if (sender is QueryDocumentDialog query)
        {
            _scriptTable(query);
        }
    }
    #endregion

    #region Private Methods / Functions
    private void ExecuteQuery(QueryDocumentDialog query)
    {
        Database? target = _getDatabase();
        if (target is null || IsExecuting)
        {
            return;
        }
        string sql = query.SelectedSql;
        if (string.IsNullOrWhiteSpace(sql))
        {
            _showError("NetDB Management Studio", "Enter or select a SQL statement to execute.");
            return;
        }
        IsExecuting = true;
        query.SetExecuting(true);
        _updateWorkspace();
        _updateDisplayState();
        Exception? previousCheckpointFailure = target.LastCheckpointException;
        _queryCancellation = new CancellationTokenSource();
        _executionTask = ExecuteQueryAsync(query, target, previousCheckpointFailure, sql, _queryCancellation);
    }

    private async Task ExecuteQueryAsync(QueryDocumentDialog query, Database target, Exception? previousCheckpointFailure,
        string sql, CancellationTokenSource cancellation)
    {
        QueryResult? result = null;
        Exception? error = null;
        try
        {
            result = await QueryRunner.RunAsync(target, sql, cancellation.Token);
        }
        catch (Exception ex)
        {
            error = ex;
        }

        try
        {
            CompleteQuery(query, target, previousCheckpointFailure, result, error);
        }
        finally
        {
            _queryCancellation = null;
            _executionTask = null;
            cancellation.Dispose();
        }
    }

    private void CompleteQuery(QueryDocumentDialog query, Database target, Exception? previousCheckpointFailure,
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
            IsExecuting = false;
            query.SetExecuting(false);
            _updateWorkspace();
            _refreshExplorer();
            _updateDisplayState();
        }
    }
    #endregion
}
