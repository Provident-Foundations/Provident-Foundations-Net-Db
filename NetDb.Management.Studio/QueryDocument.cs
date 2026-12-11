using System.Data;

namespace NetDb.Management.Studio;

/// <summary>
/// Provides a SQL editor and displays its results in an MDI document.
/// </summary>
internal sealed class QueryDocument : Form
{
    #region Public Events
    /// <summary>
    /// Occurs when the user requests execution of the query.
    /// </summary>
    public event EventHandler? ExecuteRequested;
    /// <summary>
    /// Occurs when the document's save state changes.
    /// </summary>
    public event EventHandler? DocumentStateChanged;
    #endregion

    #region Private Member Declarations
    private readonly RichTextBox _editor = new()
    {
        Dock = DockStyle.Fill,
        Font = new Font("Consolas", 10),
        AcceptsTab = true,
        WordWrap = false,
        DetectUrls = false
    };
    private readonly TabControl _output = new() { Dock = DockStyle.Fill };
    private readonly TextBox _messages = new()
    {
        Multiline = true,
        ReadOnly = true,
        Dock = DockStyle.Fill,
        ScrollBars = ScrollBars.Both,
        WordWrap = false
    };
    private readonly string _untitledName;
    private string? _fileName;
    private bool _dirty;
    private bool _executing;
    #endregion

    #region Constructor / Dispose Methods
    /// <summary>
    /// Initializes a new query document.
    /// </summary>
    /// <param name="number">The number used for an untitled document.</param>
    /// <param name="sql">The initial SQL text.</param>
    /// <param name="fileName">The source file, if the document was opened from disk.</param>
    public QueryDocument(int number, string? sql, string? fileName)
    {
        _untitledName = $"Query {number}";
        _fileName = fileName;
        Text = DocumentName;
        Width = 850;
        Height = 600;
        SplitContainer split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            Size = new Size(800, 550),
            SplitterDistance = 300
        };
        split.Panel1.Controls.Add(_editor);
        split.Panel2.Controls.Add(_output);
        Controls.Add(split);
        _editor.Text = sql ?? "";
        _dirty = fileName is null && !string.IsNullOrEmpty(sql);
        UpdateTitle();
        _editor.TextChanged += HandleTextChanged;
        _editor.KeyDown += HandleKeyDown;
        FormClosing += HandleClosing;
        ResetOutput();
    }
    #endregion

    #region Public Properties
    /// <summary>Gets whether the document has unsaved changes.</summary>
    public bool IsDirty => _dirty;
    /// <summary>Gets whether the current output contains an error.</summary>
    public bool HasError { get; private set; }
    /// <summary>Gets the selected SQL, or all SQL when there is no selection.</summary>
    public string SelectedSql => string.IsNullOrWhiteSpace(_editor.SelectedText) ? _editor.Text : _editor.SelectedText;
    #endregion

    #region Private Properties
    private string DocumentName => _fileName is null ? _untitledName : Path.GetFileName(_fileName);
    #endregion

    #region Public Methods / Functions
    /// <summary>Displays the query messages.</summary>
    public void ShowMessages() => _output.SelectedTab = _output.TabPages[_output.TabPages.Count - 1];

    /// <summary>Sets the editor state while a query is executing.</summary>
    /// <param name="value">Whether a query is executing.</param>
    public void SetExecuting(bool value)
    {
        _executing = value;
        _editor.ReadOnly = value;
    }

    /// <summary>Saves the query text.</summary>
    /// <param name="saveAs">Whether to request a new file name.</param>
    /// <returns>Whether the query was saved.</returns>
    public bool Save(bool saveAs)
    {
        string? path = _fileName;
        if (saveAs || path is null)
        {
            using SaveFileDialog dialog = new SaveFileDialog
            {
                Filter = "SQL files (*.sql)|*.sql|All files (*.*)|*.*",
                DefaultExt = "sql",
                AddExtension = true,
                FileName = path is null ? "" : Path.GetFileName(path)
            };
            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return false;
            }
            path = dialog.FileName;
        }
        try
        {
            File.WriteAllText(path, _editor.Text);
            _fileName = path;
            _dirty = false;
            UpdateTitle();
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, $"Could not save the SQL file.\n\n{ex.Message}", "Save query",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }
    }

    /// <summary>Displays the result sets and execution summary.</summary>
    /// <param name="result">The materialized query result.</param>
    public void ShowResult(QueryResult result)
    {
        ResetOutput();
        int number = 0;
        foreach (DataTable table in result.Tables)
        {
            DataGridView grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells,
                DataSource = table
            };
            grid.DefaultCellStyle.NullValue = "NULL";
            TabPage page = new TabPage($"Result {++number} ({table.Rows.Count} rows)");
            page.Controls.Add(grid);
            _output.TabPages.Insert(_output.TabPages.Count - 1, page);
        }
        _messages.Text = result.RecordsAffected < 0
            ? $"Query completed. {result.Tables.Count} result set(s)."
            : $"Query completed. {result.RecordsAffected} row(s) affected; {result.Tables.Count} result set(s).";
        _output.SelectedIndex = 0;
    }

    /// <summary>Displays an automatic checkpoint failure.</summary>
    /// <param name="error">The checkpoint failure.</param>
    public void ShowCheckpointWarning(Exception error)
    {
        _messages.AppendText(Environment.NewLine + Environment.NewLine +
            "An automatic checkpoint failed. The write may have committed; review the database before continuing." +
            Environment.NewLine + error.Message);
        _output.SelectedTab = _output.TabPages[_output.TabPages.Count - 1];
    }

    /// <summary>Displays a query execution failure.</summary>
    /// <param name="error">The execution failure.</param>
    public void ShowFailure(Exception error)
    {
        ResetOutput();
        HasError = true;
        _messages.Text = "Execution or result loading failed. Changes may have committed; check the database before retrying."
            + Environment.NewLine + Environment.NewLine + error;
        _output.SelectedIndex = 0;
    }
    #endregion

    #region Private Event Handlers
    private void HandleTextChanged(object? sender, EventArgs e)
    {
        _dirty = true;
        UpdateTitle();
    }

    private void HandleKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.F5)
        {
            e.Handled = true;
            e.SuppressKeyPress = true;
            ExecuteRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    private void HandleClosing(object? sender, FormClosingEventArgs e)
    {
        if (_executing)
        {
            e.Cancel = true;
            MessageBox.Show(this, "Wait for the query to finish before closing this window.", "Query running",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (!_dirty)
        {
            return;
        }
        DialogResult answer = MessageBox.Show(this, $"Save changes to {DocumentName}?", "Save query",
            MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
        if (answer == DialogResult.Cancel || (answer == DialogResult.Yes && !Save(false)))
        {
            e.Cancel = true;
        }
    }
    #endregion

    #region Private Methods / Functions
    private void ResetOutput()
    {
        HasError = false;
        foreach (TabPage page in _output.TabPages.Cast<TabPage>().ToArray())
        {
            page.Controls.Remove(_messages);
            _output.TabPages.Remove(page);
            page.Dispose();
        }
        TabPage messagePage = new TabPage("Messages");
        messagePage.Controls.Add(_messages);
        _output.TabPages.Add(messagePage);
        _messages.Clear();
    }

    private void UpdateTitle()
    {
        Text = DocumentName + (_dirty ? " *" : "");
        DocumentStateChanged?.Invoke(this, EventArgs.Empty);
    }
    #endregion
}
