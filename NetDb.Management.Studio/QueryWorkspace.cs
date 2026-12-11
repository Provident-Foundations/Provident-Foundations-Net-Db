using Provident.Foundations.NetDb;

namespace NetDb.Management.Studio;

/// <summary>
/// Coordinates the query documents hosted by an MDI window and their execution.
/// </summary>
internal sealed class QueryWorkspace
{
    private readonly Form _owner;
    private readonly Func<Database?> _getDatabase;
    private readonly Action _updateWorkspace;
    private readonly Action _refreshExplorer;
    private readonly Action _updateDisplayState;
    private readonly Action<string, string> _showError;
    private int _queryNumber;

    public QueryWorkspace(Form owner, Func<Database?> getDatabase, Action updateWorkspace,
        Action refreshExplorer, Action updateDisplayState, Action<string, string> showError)
    {
        _owner = owner;
        _getDatabase = getDatabase;
        _updateWorkspace = updateWorkspace;
        _refreshExplorer = refreshExplorer;
        _updateDisplayState = updateDisplayState;
        _showError = showError;
    }

    public bool IsExecuting { get; private set; }
    public QueryDocument? ActiveQuery => _owner.ActiveMdiChild as QueryDocument;
    public bool HasDocuments => _owner.MdiChildren.Length > 0;
    public bool HasUnsavedQueries => _owner.MdiChildren.OfType<QueryDocument>().Any(query => query.IsDirty);

    public void NewQuery(string? sql = null, string? fileName = null)
    {
        if (_getDatabase() is null || IsExecuting)
        {
            return;
        }

        QueryDocument query = new QueryDocument(++_queryNumber, sql, fileName) { MdiParent = _owner };
        query.ExecuteRequested += HandleExecuteRequested;
        query.DocumentStateChanged += HandleDocumentStateChanged;
        query.Show();
    }

    public void OpenSqlFile()
    {
        using OpenFileDialog dialog = new OpenFileDialog { Filter = "SQL files (*.sql)|*.sql|All files (*.*)|*.*" };
        if (dialog.ShowDialog(_owner) != DialogResult.OK)
        {
            return;
        }
        try
        {
            NewQuery(File.ReadAllText(dialog.FileName), dialog.FileName);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _showError("NetDB Management Studio", $"Could not open the SQL file.\n\n{ex.Message}");
        }
    }

    public void SaveAll()
    {
        foreach (QueryDocument query in _owner.MdiChildren.OfType<QueryDocument>())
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
        if (ActiveQuery is QueryDocument query)
        {
            ExecuteQuery(query);
        }
    }

    private void HandleExecuteRequested(object? sender, EventArgs e)
    {
        if (sender is QueryDocument query)
        {
            ExecuteQuery(query);
        }
    }

    private void HandleDocumentStateChanged(object? sender, EventArgs e) => _updateDisplayState();

    private void ExecuteQuery(QueryDocument query)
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
            _owner.BeginInvoke(() => CompleteQuery(query, target, previousCheckpointFailure, result, error));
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
            IsExecuting = false;
            query.SetExecuting(false);
            _updateWorkspace();
            _refreshExplorer();
        }
    }
}
