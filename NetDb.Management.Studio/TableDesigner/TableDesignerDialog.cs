using System.Data;
using NetDb.Management.Studio.Controls;
using Provident.Foundations.NetDb;

namespace NetDb.Management.Studio.TableDesigner;

/// <summary>
/// An MDI document in which a table is designed: its columns, keys, indexes, relationships and descriptions.
/// </summary>
/// <remarks>
/// Every change goes through <see cref="Edit"/>, which keeps a copy of the design for undo, refreshes every
/// part of the window and checks the design. Saving runs exactly the script the SQL Preview shows.
/// </remarks>
internal sealed partial class TableDesignerDialog : Form
{
    #region Public Events
    /// <summary>
    /// Occurs when the design, its title or its saved state changes.
    /// </summary>
    public event EventHandler? StateChanged;
    #endregion

    #region Private Member Declarations
    private readonly Database _database;
    private readonly Action _tablesChanged;
    private readonly string _startName;
    private readonly Stack<TableDesign> _undo = new();
    private readonly Stack<TableDesign> _redo = new();
    private TableDesign _design;
    private Dictionary<string, IReadOnlyList<string>> _otherTables = new(StringComparer.OrdinalIgnoreCase);
    private IReadOnlyList<DesignIssue> _issues = [];
    private string? _coalesceKey;
    private bool _loading;
    private bool _previewStale = true;
    private int _issueCursor;
    private string _script = string.Empty;
    #endregion

    #region Constructor / Dispose Methods
    /// <summary>
    /// Initializes a new table designer.
    /// </summary>
    /// <param name="database">The database that holds, or will hold, the table.</param>
    /// <param name="design">The design to start with.</param>
    /// <param name="tablesChanged">Called after the database's tables change, so the explorer can refresh.</param>
    public TableDesignerDialog(Database database, TableDesign design, Action tablesChanged)
    {
        _database = database;
        _design = design;
        _tablesChanged = tablesChanged;
        _startName = design.Name;
        BuildLayout();
        TypeCatalog.NamingChanged += HandleNamingChanged;
        LoadOtherTables();
        RefreshAll();
    }

    /// <summary>
    /// Releases the resources used by the dialog.
    /// </summary>
    /// <param name="disposing">True if managed resources should be disposed.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            TypeCatalog.NamingChanged -= HandleNamingChanged;
            _components?.Dispose();
        }

        base.Dispose(disposing);
    }
    #endregion

    #region Public Properties
    /// <summary>
    /// Gets the name the table has in the database; null for a table that has not been created.
    /// </summary>
    public string? SavedName => _design.Original?.Name;

    /// <summary>
    /// Gets a value indicating whether the design has changes that are not saved.
    /// </summary>
    public bool IsDirty => _undo.Count > 0;

    /// <summary>
    /// Gets the name that identifies the document.
    /// </summary>
    public string DocumentName => string.IsNullOrWhiteSpace(_design.Name) ? "(unnamed table)" : _design.Name;
    #endregion

    #region Public Methods / Functions
    /// <summary>
    /// Saves the design: creates the table, or changes it to match.
    /// </summary>
    /// <returns>True when the design is saved, or had nothing to save; false when the user must fix something or declined.</returns>
    public bool Save()
    {
        EndGridEdit();
        if (!_design.IsNew && !IsDirty)
        {
            return true;
        }

        List<DesignIssue> errors = _issues.Where(i => i.Severity == IssueSeverity.Error).ToList();
        if (errors.Count > 0)
        {
            ShowProblems(errors);
            return false;
        }

        IReadOnlyList<DesignImpact> impacts = TableDesignApplier.Analyze(_database, _design);
        List<DesignImpact> blocking = impacts.Where(i => i.IsBlocking).ToList();
        if (blocking.Count > 0)
        {
            MessageBox.Show(this, "The table cannot be saved yet:\r\n\r\n" + Bullets(blocking.Select(i => i.Message)),
                "Table Designer", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        if (impacts.Count > 0 && MessageBox.Show(this, "Saving will change the data in this table:\r\n\r\n" + Bullets(impacts.Select(i => i.Message))
            + "\r\n\r\nDo you want to continue?", "Table Designer", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
        {
            return false;
        }

        string name = _design.Name.Trim();
        try
        {
            UseWaitCursor = true;
            _design.Name = name;
            TableDesignApplier.Apply(_database, _design);
            LoadDesign(TableDesignLoader.Load(_database, name));
            LoadOtherTables();
            _tablesChanged();
            SetNote($"Saved '{name}'.");
            return true;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            MessageBox.Show(this, $"The table could not be saved, and nothing was changed.\r\n\r\n{ex.Message}", "Table Designer",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }
        finally
        {
            UseWaitCursor = false;
        }
    }

    /// <summary>
    /// Throws away the changes and shows the table as it is saved.
    /// </summary>
    public void Revert()
    {
        EndGridEdit();
        if (!IsDirty)
        {
            return;
        }

        if (MessageBox.Show(this, "Discard all changes made since the table was last saved?", "Table Designer",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
        {
            return;
        }

        try
        {
            LoadDesign(_design.Original is { } original ? TableDesignLoader.Load(_database, original.Name) : TableDesignLoader.CreateNew(_startName));
            SetNote("Changes discarded.");
        }
        catch (Exception ex) when (ex is InvalidOperationException or NotSupportedException)
        {
            MessageBox.Show(this, $"The table could not be read.\r\n\r\n{ex.Message}", "Table Designer", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    /// <summary>
    /// Undoes the last change.
    /// </summary>
    public void Undo()
    {
        if (_undo.Count == 0)
        {
            return;
        }

        EndGridEdit();
        _redo.Push(_design);
        _design = _undo.Pop();
        _coalesceKey = null;
        RefreshAll();
    }

    /// <summary>
    /// Redoes the change that was undone last.
    /// </summary>
    public void Redo()
    {
        if (_redo.Count == 0)
        {
            return;
        }

        EndGridEdit();
        _undo.Push(_design);
        _design = _redo.Pop();
        _coalesceKey = null;
        RefreshAll();
    }
    #endregion

    #region Protected Method Overrides
    /// <summary>
    /// Offers to save unsaved changes before the window closes.
    /// </summary>
    /// <param name="e">The event data.</param>
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!e.Cancel)
        {
            EndGridEdit();
        }

        if (!e.Cancel && IsDirty)
        {
            DialogResult answer = MessageBox.Show(this, $"Save changes to the design of '{DocumentName}'?", "Table Designer",
                MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
            if (answer == DialogResult.Cancel || (answer == DialogResult.Yes && !Save()))
            {
                e.Cancel = true;
            }
        }

        base.OnFormClosing(e);
    }

    /// <summary>
    /// Handles the designer's keyboard shortcuts.
    /// </summary>
    /// <param name="msg">The window message.</param>
    /// <param name="keyData">The key pressed.</param>
    /// <returns>True when the key was handled.</returns>
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        switch (keyData)
        {
            case Keys.Control | Keys.S:
                Save();
                return true;
            case Keys.Control | Keys.Z when !IsTextBeingEdited():
                Undo();
                return true;
            case Keys.Control | Keys.Y or (Keys.Control | Keys.Shift | Keys.Z) when !IsTextBeingEdited():
                Redo();
                return true;
            default:
                return base.ProcessCmdKey(ref msg, keyData);
        }
    }
    #endregion

    #region Private Methods / Functions
    private void LoadDesign(TableDesign design)
    {
        _design = design;
        _undo.Clear();
        _redo.Clear();
        _coalesceKey = null;
        RefreshAll();
    }

    /// <summary>
    /// Applies a change to the design, keeping a copy for undo and refreshing the window.
    /// </summary>
    /// <param name="change">The change.</param>
    /// <param name="coalesceKey">
    /// A key for changes that should undo together, such as the letters typed in one box; null for a change of its own.
    /// </param>
    private void Edit(Action change, string? coalesceKey = null)
    {
        if (_loading)
        {
            return;
        }

        if (coalesceKey is null || coalesceKey != _coalesceKey || _undo.Count == 0)
        {
            _undo.Push(_design.Clone());
            _redo.Clear();
        }

        _coalesceKey = coalesceKey;
        change();
        _design.Normalize();
        _noteText = string.Empty;
        RefreshAll();
    }

    private void RefreshAll()
    {
        _loading = true;
        try
        {
            _issues = TableDesignValidator.Validate(_design, OtherTablesForValidation());
            _previewStale = true;
            SetText(_nameBox, _design.Name);
            SetText(_descriptionBox, _design.Description ?? string.Empty);
            RefreshGrid();
            RefreshProperties();
            RefreshKeys();
            RefreshRelationships();
            RefreshPreview();
            UpdateToolbar();
            UpdateBanner();
            UpdateInfoBar();
            UpdateStatus();
        }
        finally
        {
            _loading = false;
        }

        Text = (_design.IsNew ? "New table: " : "Design: ") + DocumentName + (IsDirty ? " *" : string.Empty);
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    private void LoadOtherTables()
    {
        var tables = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase);
        _database.Read(() =>
        {
            foreach (string name in _database.TableNames)
            {
                tables[name] = _database.Table(name).Columns.Cast<DataColumn>().Select(c => c.ColumnName).ToList();
            }
        });
        _otherTables = tables;
    }

    private Dictionary<string, IReadOnlyList<string>> OtherTablesForValidation() =>
        _otherTables.Where(t => !string.Equals(t.Key, _design.Original?.Name, StringComparison.OrdinalIgnoreCase))
            .ToDictionary(t => t.Key, t => t.Value, StringComparer.OrdinalIgnoreCase);

    private void RefreshPreview()
    {
        if (!_previewStale || _tabs.SelectedTab != _previewPage)
        {
            return;
        }

        _previewStale = false;
        string text;
        if (_issues.Any(i => i.Severity == IssueSeverity.Error))
        {
            text = "-- Fix the problems shown above to see the script.";
        }
        else
        {
            try
            {
                _script = TableDesignScriptBuilder.Build(_design);
                text = _script.Length == 0 ? "-- No changes to save." : _script;
            }
            catch (InvalidOperationException ex)
            {
                text = "-- " + ex.Message;
            }
        }

        SetText(_preview, text);
    }

    private void SetNote(string note)
    {
        _noteText = note;
        UpdateStatus();
    }

    private void ShowProblems(List<DesignIssue> errors)
    {
        MessageBox.Show(this, "The table cannot be saved until these problems are fixed:\r\n\r\n"
            + Bullets(errors.Take(8).Select(i => i.Message)) + (errors.Count > 8 ? $"\r\n…and {errors.Count - 8} more." : string.Empty),
            "Table Designer", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        GoToIssue(errors[0]);
    }

    private void GoToIssue(DesignIssue issue)
    {
        switch (issue.Target)
        {
            case ColumnDesign column:
                _tabs.SelectedTab = _columnsPage;
                int row = _design.Columns.IndexOf(column);
                if (row >= 0)
                {
                    SelectRow(row, ColumnFor(issue.Property));
                }

                break;
            case IndexDesign index:
                _tabs.SelectedTab = _keysPage;
                int indexRow = _design.Indexes.IndexOf(index);
                if (indexRow >= 0)
                {
                    _indexList.SelectedIndex = indexRow;
                }

                break;
            case ForeignKeyDesign key:
                _tabs.SelectedTab = _relationsPage;
                int keyRow = _design.ForeignKeys.IndexOf(key);
                if (keyRow >= 0)
                {
                    _relationList.SelectedIndex = keyRow;
                }

                break;
            default:
                _tabs.SelectedTab = _columnsPage;
                _nameBox.Focus();
                break;
        }
    }

    private bool IsTextBeingEdited()
    {
        Control? focused = this;
        while (focused is ContainerControl container && container.ActiveControl is { } next)
        {
            focused = next;
        }

        return focused is TextBoxBase or ComboBox { DropDownStyle: not ComboBoxStyle.DropDownList } or NumericUpDown
            || (focused == _grid && _grid.IsCurrentCellInEditMode);
    }

    private static void SetText(Control control, string text)
    {
        if (!string.Equals(control.Text, text, StringComparison.Ordinal))
        {
            control.Text = text;
        }
    }

    private static string Bullets(IEnumerable<string> lines) => string.Join("\r\n", lines.Select(l => "•  " + l));
    #endregion
}
