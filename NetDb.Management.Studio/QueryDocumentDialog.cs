using NetDb.Management.Studio.Controls;
using Provident.Foundations.Common;
using Provident.Foundations.IO;
using Provident.Foundations.WinForm.Dialogs;
using System.ComponentModel;
using System.Data;
using System.Globalization;

namespace NetDb.Management.Studio;

/// <summary>
/// Provides a SQL editor and displays its results in an MDI document.
/// </summary>
internal sealed partial class QueryDocumentDialog : ProvidentDialogBase
{
    #region Public Events
    /// <summary>
    /// Occurs when the user requests execution of the query.
    /// </summary>
    public event EventHandler? ExecuteRequested;
    /// <summary>
    /// Occurs when the user requests cancellation of the running query.
    /// </summary>
    public event EventHandler? CancelRequested;
    /// <summary>
    /// Occurs when the document's save state changes.
    /// </summary>
    public event EventHandler? DocumentStateChanged;
    /// <summary>Occurs when a CREATE script is requested for the selected table.</summary>
    public event EventHandler? ScriptTableRequested;
    internal event Action<string>? FileSaved;
    #endregion

    #region Private Member Declarations
    /// <summary>
    /// The title used while the document has no file.
    /// </summary>
    private readonly string _untitledName;

    /// <summary>
    /// The name of the file the document was opened from or saved to.
    /// </summary>
    private string? _fileName;

    /// <summary>
    /// The SQL the editor starts with.
    /// </summary>
    private string? _startSql;

    /// <summary>
    /// Indicates whether the document has unsaved changes.
    /// </summary>
    private bool _dirty;

    /// <summary>
    /// Indicates whether a query is executing.
    /// </summary>
    private bool _executing;

    #endregion

    #region Constructor / Dispose Methods
    /// <summary>
    /// Initializes an empty query document for the designer.
    /// </summary>
    public QueryDocumentDialog() : this(1, null, null)
    {
    }

    /// <summary>
    /// Initializes a new query document.
    /// </summary>
    /// <param name="number">
    /// An integer specifying the sequential query number used for the title in an untitled document.
    /// </param>
    /// <param name="sql">
    /// A string containing the initial SQL text for the query editor.
    /// </param>
    /// <param name="fileName">
    /// A string containing the name of the source file, if the document was opened from disk.
    /// </param>
    public QueryDocumentDialog(int number, string? sql, string? fileName)
    {
        _untitledName = $"Query {number}";
        _fileName = fileName;
        _startSql = sql;
        InitializeComponent();
        QueryEditorMenu.Renderer = StudioToolStripRenderer.Instance;
        SqlEditorLineNumbers lineNumbers = new SqlEditorLineNumbers(QueryEditor);
        Splitter.Panel1.Controls.Add(lineNumbers);
        Splitter.Panel1.Controls.SetChildIndex(lineNumbers, 1);
    }

    /// <summary>
    /// Clean up any resources being used.
    /// </summary>
    /// <param name="disposing">True if managed resources should be disposed.</param>
    protected override void Dispose(bool disposing)
    {
        if (!IsDisposed && disposing)
        {
            components?.Dispose();
        }

        _fileName = null;
        _startSql = null;
        components = null;
        base.Dispose(disposing);
    }
    #endregion

    #region Public Properties
    /// <summary>
    /// Gets whether the current output contains an error.
    /// </summary>
    /// <value>
    /// <b>true</b> if the output contains an error; otherwise, <b>false</b>.
    /// </value>
    public bool HasError
    {
        get; private set;
    }

    /// <summary>
    /// Gets whether the document has unsaved changes.
    /// </summary>
    /// <value>
    /// <b>true</b> if there are unsaved changes; otherwise, <b>false</b>.
    /// </value>
    public bool IsDirty => _dirty;

    /// <summary>
    /// Gets the selected SQL, or all SQL when there is no selection.
    /// </summary>
    /// <value>
    /// A string containing the SQL code.
    /// </value>
    public string SelectedSql
    {
        get
        {
            if (string.IsNullOrWhiteSpace(QueryEditor.SelectedText))
            {
                return QueryEditor.Text;
            }
            else
            {
                return QueryEditor.SelectedText;
            }
        }
    }
    #endregion

    #region Protected Method Overrides
    /// <summary>
    /// Initializes the dialog and dialog state based on the data content.
    /// </summary>
    protected override void InitializeDataContent()
    {
        QueryEditorMenu.Visible = !IsMdiChild;
        Text = DocumentName;
        QueryEditor.Text = _startSql ?? string.Empty;
        _dirty = _fileName is null && !string.IsNullOrEmpty(_startSql);
        UpdateTitle();
        ResetOutput();
    }

    /// <summary>
    /// Creates and assigns event handlers for the dialog controls.
    /// </summary>
    protected override void AssignEventHandlers()
    {
        // Query Text Editor Events.
        QueryEditor.TextChanged += HandleTextChanged;
        QueryEditor.KeyDown += HandleKeyDown;

        // Edit Menu
        EditMenuFind.Click += HandleEditMenuFindClicked;
        EditMenuReplace.Click += HandleEditMenuReplaceClicked;
        EditMenuCut.Click += HandleEditMenuCutClicked;
        EditMenuCopy.Click += HandleEditMenuCopyClicked;
        EditMenuPaste.Click += HandleEditMenuPasteClicked;
        EditMenuDelete.Click += HandleEditMenuDeleteClicked;
        EditMenuSelectAll.Click += HandleEditMenuSelectAllClicked;
        EditMenuInsertFile.Click += HandleEditMenuInsertFileClicked;

        // Query Menu
        QueryMenuExecute.Click += HandleExecuteClick;
        QueryMenuCancelStop.Click += HandleCancelClick;
        QueryMenuParse.Click += HandleParseClick;

        // Table Menu
        TableMenuCreateTableScript.Click += HandleCreateTableScriptClick;
        TableMenuCreateTableTemplate.Click += HandleCreateTableTemplateClick;
        TableMenuUseTemplate.Click += HandleUseTemplateClick;
    }

    /// <summary>
    /// Removes the event handlers for the dialog controls.
    /// </summary>
    protected override void RemoveEventHandlers()
    {
        // Query Text Editor Events.
        QueryEditor.TextChanged -= HandleTextChanged;
        QueryEditor.KeyDown -= HandleKeyDown;

        // Edit Menu
        EditMenuFind.Click -= HandleEditMenuFindClicked;
        EditMenuReplace.Click -= HandleEditMenuReplaceClicked;
        EditMenuCut.Click -= HandleEditMenuCutClicked;
        EditMenuCopy.Click -= HandleEditMenuCopyClicked;
        EditMenuPaste.Click -= HandleEditMenuPasteClicked;
        EditMenuDelete.Click -= HandleEditMenuDeleteClicked;
        EditMenuSelectAll.Click -= HandleEditMenuSelectAllClicked;
        EditMenuInsertFile.Click -= HandleEditMenuInsertFileClicked;

        // Query Menu
        QueryMenuExecute.Click -= HandleExecuteClick;
        QueryMenuCancelStop.Click -= HandleCancelClick;
        QueryMenuParse.Click -= HandleParseClick;

        // Table Menu
        TableMenuCreateTableScript.Click -= HandleCreateTableScriptClick;
        TableMenuCreateTableTemplate.Click -= HandleCreateTableTemplateClick;
        TableMenuUseTemplate.Click -= HandleUseTemplateClick;
    }

    /// <summary>
    /// Sets the display state for the dialog and contained controls based on the data content.
    /// </summary>
    protected override void SetDisplayState()
    {
        bool hasText = QueryEditor.Text.Length > 0;
        bool canPaste = Clipboard.ContainsData("Text");
        bool canCutCopy = QueryEditor.SelectionLength > 0;

        EditMenuCut.Enabled = canCutCopy;
        EditMenuCopy.Enabled = canCutCopy;
        EditMenuPaste.Enabled = canPaste;
        EditMenuDelete.Enabled = canCutCopy;
        EditMenuSelectAll.Enabled = hasText;
        EditMenuFind.Enabled = hasText;
        EditMenuReplace.Enabled = hasText;

        QueryMenu.Enabled = true;
        QueryMenuExecute.Enabled = hasText && !_executing;
        QueryMenuParse.Enabled = hasText && !_executing;
        QueryMenuCancelStop.Enabled = _executing;
    }

    /// <summary>
    /// Sets the state of the dialog when busy.
    /// </summary>
    protected override void SetPreLoadState()
    {
        Cursor = Cursors.WaitCursor;
        EditMenu.Enabled = false;
        QueryMenu.Enabled = false;
        TableMenu.Enabled = false;
        QueryEditor.Enabled = false;
        OutputTabs.Enabled = false;
        Application.DoEvents();
        SuspendLayout();
    }

    /// <summary>
    /// Sets the state of the dialog when idle.
    /// </summary>
    protected override void SetPostLoadState()
    {
        Cursor = Cursors.Default;
        EditMenu.Enabled = true;
        QueryMenu.Enabled = true;
        TableMenu.Enabled = true;
        QueryEditor.Enabled = true;
        OutputTabs.Enabled = true;
        ResumeLayout();
    }

    /// <summary>
    /// Provides a virtual method for executing code before the form is closed, allowing the 
    /// caller to cancel the close operation.
    /// </summary>
    /// <param name="e">
    /// The <see cref="FormClosingEventArgs"/> event arguments instance from the 
    /// <see cref="Form.FormClosing"/> event.
    /// </param>
    protected override void OnPreFormClosing(FormClosingEventArgs e)
    {
        if (_executing)
        {
            e.Cancel = true;
            ShowMessage("Query Running", "Wait for the query to finish before closing this window.");
        }
        else
        {
            if (_dirty)
            {
                DialogResult result = MessageBox.Show(this, $"Save changes to {DocumentName}?", "Save Query?", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
                if (result == DialogResult.Yes)
                {
                    e.Cancel = !Save(false);
                }
                else if (result == DialogResult.Cancel)
                {
                    e.Cancel = true;
                }
            }
        }
    }
    #endregion

    #region Private Properties
    /// <summary>
    /// Gets the document name for display purposes.
    /// </summary>
    /// <value>
    /// A string containing the document name, or "Untitled" when the document has not been saved.
    /// </value>
    private string DocumentName => _fileName is null ? _untitledName : Path.GetFileName(_fileName);
    #endregion

    #region Public Methods / Functions
    /// <summary>
    /// Runs an action on the user interface thread of this dialog.
    /// </summary>
    /// <param name="target">
    /// The <see cref="Action"/> to run.
    /// </param>
    public void ExecuteInMainThread(Action target)
    {
        ContinueInMainThread(target);
    }

    /// <summary>
    /// Displays the query messages.
    /// </summary>
    public void ShowMessages() => OutputTabs.SelectedTab = MessagePage;

    /// <summary>Inserts SQL at the current selection.</summary>
    /// <param name="sql">The SQL to insert.</param>
    public void InsertSql(string sql)
    {
        QueryEditor.SelectedText = sql;
        QueryEditor.Focus();
        SetDisplayState();
    }

    /// <summary>
    /// Sets the editor state while a query is executing.
    /// </summary>
    /// <param name="value">
    /// A value indicating whether a query is executing.
    /// </param>
    public void SetExecuting(bool value)
    {
        ContinueInMainThread(() =>
        {
            _executing = value;
            QueryEditor.ReadOnly = value;
            if (value)
            {
                SetPreLoadState();
            }
            else
            {
                SetPostLoadState();
            }

            SetDisplayState();
        });
    }

    /// <summary>
    /// Saves the query text to a file.
    /// </summary>
    /// <param name="saveAs">
    /// A value indicating whether to request a new file name.
    /// </param>
    /// <returns>
    /// A value indicting whether the query was saved.
    /// </returns>
    public bool Save(bool saveAs)
    {
        bool saved = false;

        string? path = _fileName;
        if (saveAs || path is null)
        {
            path = GetSaveAsFileName();
        }

        if (path is not null)
        {
            string? message = SaveSqlQueryFile(path, QueryEditor.Text);
            saved = message is null;
            if (!saved)
            {
                ShowError("Save Query Failed", message!);
            }
            else
            {
                FileSaved?.Invoke(path);
            }
        }
        return saved;
    }

    /// <summary>
    /// Displays the result sets and execution summary.
    /// </summary>
    /// <param name="result">
    /// A <see cref="QueryResult"/> containing the materialized query result.
    /// </param>
    public void ShowResult(QueryResult result)
    {
        ResetOutput();
        int number = 0;
        foreach (DataTable table in result.Tables)
        {
            DataGridView grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                BackgroundColor = SystemColors.Window,
                BorderStyle = BorderStyle.None,
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                EnableHeadersVisualStyles = false,
                GridColor = SystemColors.ControlDark,
                ReadOnly = true,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells
            };

            grid.ColumnHeadersDefaultCellStyle.BackColor = SystemColors.Control;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = SystemColors.ControlText;
            grid.DefaultCellStyle.BackColor = SystemColors.Window;
            grid.DefaultCellStyle.ForeColor = SystemColors.WindowText;
            grid.DefaultCellStyle.Padding = new Padding(6, 0, 6, 0);
            grid.DefaultCellStyle.NullValue = "NULL";
            grid.AlternatingRowsDefaultCellStyle.BackColor = SystemColors.Control;
            grid.AlternatingRowsDefaultCellStyle.ForeColor = SystemColors.ControlText;
            grid.CellFormatting += FormatResultCell;
            grid.DataSource = table;
            var resultsPage = new TabPage
            {
                ImageIndex = 1,
                Text = $"Result {++number} ({table.Rows.Count} rows)",
                ToolTipText = $"Result set {number} with {table.Rows.Count} row(s)."
            };
            resultsPage.Controls.Add(grid);
            OutputTabs.TabPages.Insert(OutputTabs.TabPages.Count - 1, resultsPage);
        }
        MessagesText.Text = result.RecordsAffected < 0
            ? $"Query completed. {result.Tables.Count} result set(s)."
            : $"Query completed. {result.RecordsAffected} row(s) affected; {result.Tables.Count} result set(s).";
        OutputTabs.SelectedIndex = 0;
    }

    /// <summary>
    /// Formats TIME values in a result grid as HH:mm:ss.
    /// </summary>
    /// <param name="sender">The grid raising the event.</param>
    /// <param name="e">The <see cref="DataGridViewCellFormattingEventArgs"/> instance containing the event data.</param>
    private static void FormatResultCell(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.Value is Time time)
        {
            e.Value = string.Create(CultureInfo.InvariantCulture, $"{time.Hour:D2}:{time.Minute:D2}:{time.Second:D2}");
            e.FormattingApplied = true;
        }
    }

    /// <summary>
    /// Displays an automatic checkpoint failure.
    /// </summary>
    /// <param name="error">
    /// An <see cref="Exception"/> specifying the checkpoint failure.
    /// </param>
    public void ShowCheckpointWarning(Exception error)
    {
        MessagesText.AppendText(
            Environment.NewLine + Environment.NewLine +
            "An automatic checkpoint failed. The write may have committed; review the database before continuing." +
            Environment.NewLine + error.Message);
        OutputTabs.SelectedTab = OutputTabs.TabPages[OutputTabs.TabPages.Count - 1];
    }

    /// <summary>
    /// Displays a query execution failure.
    /// </summary>
    /// <param name="error">
    /// An <see cref="Exception"/> specifying the execution failure.
    /// </param>
    public void ShowFailure(Exception error)
    {
        ResetOutput();
        HasError = true;
        MessagesText.Text = "Execution or result loading failed. Changes may have committed; check the database before retrying."
            + Environment.NewLine + Environment.NewLine + error.Message;
        OutputTabs.SelectedIndex = 0;
    }
    #endregion

    #region Private Event Handlers

    #region Query Editor Text Box Events
    /// <summary>
    /// Handles the event when the content of the query text changes.
    /// </summary>
    /// <param name="sender">The object raising the event.</param>
    /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
    private void HandleTextChanged(object? sender, EventArgs e)
    {
        if (!_dirty)
        {
            _dirty = true;
            UpdateTitle();
        }
    }

    /// <summary>
    /// Handles the event when a key is pressed in the text editor; F5 requests execution.
    /// </summary>
    /// <param name="sender">The object raising the event.</param>
    /// <param name="e">The <see cref="KeyEventArgs"/> instance containing the event data.</param>
    private void HandleKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.F5 && e.Modifiers == Keys.None)
        {
            e.Handled = true;
            e.SuppressKeyPress = true;
            ExecuteRequested?.Invoke(this, EventArgs.Empty);
            QueryEditor.Focus();
        }
    }
    #endregion

    #region Edit Menu Events
    /// <summary>
    /// Handles the event when the Edit -> Find... menu item is clicked.
    /// </summary>
    /// <param name="sender">The object raising the event.</param>
    /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
    private void HandleEditMenuFindClicked(object? sender, EventArgs e)
    {
        SetPreLoadState();
        TextFindDialog dialog = new TextFindDialog(QueryEditor);
        dialog.ShowDialog();
        dialog.Dispose();
        QueryEditor.Focus();
        SetPostLoadState();
    }

    /// <summary>
    /// Handles the event when the Edit -> Replace... menu item is clicked.
    /// </summary>
    /// <param name="sender">The object raising the event.</param>
    /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
    private void HandleEditMenuReplaceClicked(object? sender, EventArgs e)
    {
        using var dialog = new TextReplaceDialog(QueryEditor);
        dialog.ShowDialog(this);
        QueryEditor.Focus();
        SetDisplayState();
    }

    /// <summary>
    /// Handles the event when the Edit -> Cut menu item is clicked.
    /// </summary>
    /// <param name="sender">The object raising the event.</param>
    /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
    private void HandleEditMenuCutClicked(object? sender, EventArgs e)
    {
        if (QueryEditor.SelectionLength > 0)
        {
            Clipboard.SetText(QueryEditor.SelectedText);
            QueryEditor.SelectedText = string.Empty;
        }
        QueryEditor.Focus();
        SetDisplayState();
    }

    /// <summary>
    /// Handles the event when the Edit -> Copy menu item is clicked.
    /// </summary>
    /// <param name="sender">The object raising the event.</param>
    /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
    private void HandleEditMenuCopyClicked(object? sender, EventArgs e)
    {
        if (QueryEditor.SelectionLength > 0)
        {
            Clipboard.SetText(QueryEditor.SelectedText);
        }
        QueryEditor.Focus();
    }

    /// <summary>
    /// Handles the event when the Edit -> Paste menu item is clicked.
    /// </summary>
    /// <param name="sender">The object raising the event.</param>
    /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
    private void HandleEditMenuPasteClicked(object? sender, EventArgs e)
    {
        DataFormats.Format textFormat = DataFormats.GetFormat(DataFormats.Text);
        if (QueryEditor.CanPaste(textFormat))
        {
            QueryEditor.Paste(textFormat);
        }
        QueryEditor.Focus();
        SetDisplayState();
    }

    /// <summary>
    /// Handles the event when the Edit -> Delete menu item is clicked.
    /// </summary>
    /// <param name="sender">The object raising the event.</param>
    /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
    private void HandleEditMenuDeleteClicked(object? sender, EventArgs e)
    {
        if (QueryEditor.SelectionLength > 0)
        {
            QueryEditor.SelectedText = string.Empty;
        }
        QueryEditor.Focus();
        SetDisplayState();
    }

    /// <summary>
    /// Handles the event when the Edit -> Select All menu item is clicked.
    /// </summary>
    /// <param name="sender">The object raising the event.</param>
    /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
    private void HandleEditMenuSelectAllClicked(object? sender, EventArgs e)
    {
        QueryEditor.SelectAll();
        SetDisplayState();
    }

    /// <summary>
    /// Handles the event when the Edit -> Insert File... menu item is clicked.
    /// </summary>
    /// <param name="sender">The object raising the event.</param>
    /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
    private void HandleEditMenuInsertFileClicked(object? sender, EventArgs e)
    {
        SetPreLoadState();
        string? fileName = GetTextFileNameToOpen();
        if (fileName is not null)
        {
            string? newText = SafeIO.ReadTextFromFile(fileName, false);
            if (newText is not null)
            {
                QueryEditor.SelectedText = newText;
            }
        }
        QueryEditor.Focus();
        SetDisplayState();
        SetPostLoadState();
    }
    #endregion

    #region Query Menu Events
    /// <summary>
    /// Handles the event when the Query -> Execute menu item is clicked or an execute button is clicked.
    /// </summary>
    /// <param name="sender">The object raising the event.</param>
    /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
    private void HandleExecuteClick(object? sender, EventArgs e)
    {
        ExecuteRequested?.Invoke(this, EventArgs.Empty);
        QueryEditor.Focus();
    }

    /// <summary>
    /// Handles the event when the Query -> Cancel/Stop menu item is clicked.
    /// </summary>
    /// <param name="sender">The object raising the event.</param>
    /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
    private void HandleCancelClick(object? sender, EventArgs e)
    {
        CancelRequested?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Handles the event when the Parse Menu item or the Parse toolbar button is clicked.
    /// </summary>
    /// <param name="sender">The object raising the event.</param>
    /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
    private void HandleParseClick(object? sender, EventArgs e) => ParseQuery();

    /// <summary>Validates the selected SQL, or the whole script, without executing it.</summary>
    public void ParseQuery()
    {
        SetPreLoadState();

        string sql = SelectedSql;
        if (string.IsNullOrWhiteSpace(sql))
        {
            HasError = true;
            MessagesText.Text = "Enter or select a SQL statement to parse.";
        }
        else
        {
            try
            {
                QueryEditor.ValidateSyntax(sql);
                HasError = false;
                MessagesText.Text = "Parse completed successfully. No statements were executed.";
            }
            catch (FormatException ex)
            {
                HasError = true;
                MessagesText.Text = ex.Message;
            }
        }
        OutputTabs.SelectedTab = MessagePage;
        OnDocumentStateChanged(EventArgs.Empty);

        SetDisplayState();
        SetPostLoadState();
    }
    #endregion

    #region Table Menu Events
    /// <summary>
    /// Handles the event when the Table Menu -> Create Table Script item is clicked.
    /// </summary>
    /// <param name="sender">The object raising the event.</param>
    /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
    private void HandleCreateTableScriptClick(object? sender, EventArgs e)
    {
        ScriptTableRequested?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Handles the event when the Table Menu -> Create Table Template item is clicked.
    /// </summary>
    /// <param name="sender">The object raising the event.</param>
    /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
    private void HandleCreateTableTemplateClick(object? sender, EventArgs e)
    {
        string sql = SelectedSql;
        if (string.IsNullOrWhiteSpace(sql))
        {
            ShowMessage("Create Template", "Enter or select SQL to save as a template.");
            return;
        }
        using var dialog = new SaveFileDialog { Filter = "SQL templates (*.sql)|*.sql|All files (*.*)|*.*", DefaultExt = "sql", AddExtension = true, Title = "Save SQL Template" };
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }
        try
        {
            SaveTemplate(dialog.FileName, sql);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            ShowError("Save Template Failed", ex.Message);
        }
    }

    /// <summary>
    /// Handles the event when the Table Menu -> Use Template item is clicked.
    /// </summary>
    /// <param name="sender">The object raising the event.</param>
    /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
    private void HandleUseTemplateClick(object? sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog { Filter = "SQL templates (*.sql)|*.sql|All files (*.*)|*.*", Title = "Open SQL Template" };
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }
        try
        {
            InsertTemplate(dialog.FileName);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            ShowError("Open Template Failed", ex.Message);
        }
    }

    internal static void SaveTemplate(string path, string sql) => File.WriteAllText(path, sql);

    internal void InsertTemplate(string path) => InsertSql(File.ReadAllText(path));

    #endregion

    #endregion

    #region Event Methods
    /// <summary>
    /// Raises the <see cref="DocumentStateChanged"/> event.
    /// </summary>
    /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
    private void OnDocumentStateChanged(EventArgs e)
    {
        ContinueInMainThread(() =>
        {
            DocumentStateChanged?.Invoke(this, EventArgs.Empty);
        });
    }
    #endregion

    #region Private Methods / Functions
    /// <summary>
    /// Resets the output display.
    /// </summary>
    private void ResetOutput()
    {
        SetPreLoadState();
        ContinueInMainThread(() =>
        {
            HasError = false;
            foreach (TabPage page in OutputTabs.TabPages.Cast<TabPage>().Where(p => p != MessagePage).ToList())
            {
                OutputTabs.TabPages.Remove(page);
                page.Dispose();
            }
            Application.DoEvents();
            MessagesText.Clear();
        });
        SetDisplayState();
        SetPostLoadState();
    }

    /// <summary>
    /// Updates the dialog title.
    /// </summary>
    private void UpdateTitle()
    {
        Text = DocumentName + (_dirty ? " *" : "");
        OnDocumentStateChanged(EventArgs.Empty);
    }

    /// <summary>
    /// Displays the open file dialog to get a file name for a text file to load.
    /// </summary>
    /// <returns>The selected file name, or null if no file was selected.</returns>
    private string? GetTextFileNameToOpen()
    {
        string? fileName = null;

        OpenFileDialog dialog = new OpenFileDialog
        {
            Filter = "SQL files (*.sql)|*.sql|Text Files (*.txt)|*.txt|All files (*.*)|*.*",
            DefaultExt = "sql",
            AddExtension = true,
            CheckFileExists = true,
            CheckPathExists = true,
            AutoUpgradeEnabled = true,
            AddToRecent = true,
            Multiselect = false,
            SupportMultiDottedExtensions = true,
            FileName = _fileName is null ? string.Empty : Path.GetFileName(_fileName)
        };

        DialogResult result = dialog.ShowDialog(this);
        if (result == DialogResult.OK)
        {
            fileName = dialog.FileName;
        }
        dialog.Dispose();
        return fileName;
    }

    /// <summary>
    /// Displays the save file dialog to get a file name for the query.
    /// </summary>
    /// <returns>The selected file name, or null if no file was selected.</returns>
    private string? GetSaveAsFileName()
    {
        string? fileName = null;

        SaveFileDialog dialog = new SaveFileDialog
        {
            Filter = "SQL files (*.sql)|*.sql|All files (*.*)|*.*",
            DefaultExt = "sql",
            AddExtension = true,
            FileName = _fileName is null ? string.Empty : Path.GetFileName(_fileName)
        };

        DialogResult result = dialog.ShowDialog(this);
        if (result == DialogResult.OK)
        {
            fileName = dialog.FileName;
        }
        dialog.Dispose();
        return fileName;
    }
    /// <summary>
    /// Writes the query to a file and marks the document as saved.
    /// </summary>
    /// <param name="pathAndFileName">The file to write.</param>
    /// <param name="sqlText">The SQL to write.</param>
    /// <returns>An error message, or null if the file was saved.</returns>
    private string? SaveSqlQueryFile(string pathAndFileName, string sqlText)
    {
        string? result = null;

        try
        {
            File.WriteAllText(pathAndFileName, sqlText);
            _fileName = pathAndFileName;
            _dirty = false;
            UpdateTitle();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            result = $"Could not save the SQL file.\n\n{ex.Message}";
        }
        return result;
    }
    #endregion
}
