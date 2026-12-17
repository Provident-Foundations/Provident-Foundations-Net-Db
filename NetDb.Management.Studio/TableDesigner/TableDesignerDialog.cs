using System.Data;
using System.Globalization;
using System.Runtime.CompilerServices;
using NetDb.Management.Studio.Controls;
using Provident.Foundations.NetDb;

namespace NetDb.Management.Studio.TableDesigner;

/// <summary>
/// An MDI document in which a table is designed: its columns, keys, indexes, relationships and descriptions.
/// </summary>
/// <remarks>
/// Every change goes through <see cref="Edit"/>, which keeps a copy of the design for undo, refreshes every
/// part of the window and checks the design. Saving runs exactly the script the SQL Preview shows. The layout
/// is in TableDesignerDialog.Designer.cs.
/// </remarks>
internal sealed partial class TableDesignerDialog : Form
{
    #region Private Constants
    private const int MarkerColumn = 0;
    private const int NameColumn = 1;
    private const int TypeColumn = 2;
    private const int LengthColumn = 3;
    private const int NullColumn = 4;
    private const int DefaultColumn = 5;
    private const int DescriptionColumn = 6;
    private const string DragFormat = "NetDb.TableDesigner.Row";
    #endregion

    #region Private Types
    private sealed record RuleChoice(string Text, Rule Rule)
    {
        public override string ToString() => Text;
    }
    #endregion

    #region Public Events
    /// <summary>
    /// Occurs when the design, its title or its saved state changes.
    /// </summary>
    public event EventHandler? StateChanged;
    #endregion

    #region Private Member Declarations
    private static readonly RuleChoice[] RuleChoices =
    [
        new("No action", Rule.None),
        new("Cascade - follow the parent", Rule.Cascade),
        new("Set to null", Rule.SetNull),
        new("Set to the default value", Rule.SetDefault),
    ];

    private readonly Database _database;
    private readonly Action _tablesChanged;
    private readonly string _startName;
    private readonly Stack<TableDesign> _undo = new();
    private readonly Stack<TableDesign> _redo = new();
    private readonly List<Image> _images = [];
    private TableDesign _design;
    private Dictionary<string, IReadOnlyList<string>> _otherTables = new(StringComparer.OrdinalIgnoreCase);
    private IReadOnlyList<DesignIssue> _issues = [];
    private string? _coalesceKey;
    private bool _loading;
    private bool _previewStale = true;
    private int _issueCursor;
    private string _script = string.Empty;
    private string _noteText = string.Empty;
    private string? _pendingName;
    private int _dragRow = -1;
    private Point _dragOrigin;
    private int _dropRow = -1;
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
        InitializeComponent();
        ApplyRuntimeSettings();
        TypeCatalog.NamingChanged += HandleNamingChanged;
        Disposed += HandleDisposed;
        LoadOtherTables();
        RefreshAll();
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

    #region Private Methods / Functions - Window Setup
    /// <summary>
    /// Sets up what the designer cannot: toolbar images, list contents and the virtual grid.
    /// </summary>
    private void ApplyRuntimeSettings()
    {
        _toolbar.Renderer = StudioToolStripRenderer.Instance;
        Color ink = SystemColors.ControlText;
        _saveButton.Image = Glyph("\uE74E", DesignerTheme.Accent);
        _revertButton.Image = Glyph("\uE777", ink);
        _undoButton.Image = Glyph("\uE7A7", ink);
        _redoButton.Image = Glyph("\uE7A6", ink);
        _keyButton.Image = KeyGlyph();
        _addButton.Image = Glyph("\uE710", ink);
        _deleteButton.Image = Glyph("\uE74D", DesignerTheme.Problem);
        _upButton.Image = Glyph("\uE74A", ink);
        _downButton.Image = Glyph("\uE74B", ink);
        _copyButton.Image = Glyph("\uE8C8", ink);
        _namingButton.Image = Glyph("\uE8D2", ink);
        UpdateNamingMenu();

        FillTypeItems();
        _grid.RowCount = 1;
        _deleteRuleBox.Items.AddRange(RuleChoices.Cast<object>().ToArray());
        _updateRuleBox.Items.AddRange(RuleChoices.Cast<object>().ToArray());
    }

    private Image Glyph(string glyph, Color color)
    {
        Bitmap image = DesignerTheme.GlyphImage(glyph, color);
        _images.Add(image);
        return image;
    }

    private Image KeyGlyph()
    {
        Bitmap image = DesignerTheme.KeyImage(DesignerTheme.KeyColor);
        _images.Add(image);
        return image;
    }
    #endregion

    #region Private Methods / Functions - Design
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

    #region Private Methods / Functions - Toolbar, Banner and Status
    private void UpdateNamingMenu()
    {
        bool sql = TypeCatalog.Naming == TypeNaming.Sql;
        _sqlNamesItem.Checked = sql;
        _dotNetNamesItem.Checked = !sql;
        _namingButton.Text = sql ? "Types: SQL" : "Types: .NET";
    }

    private void UpdateToolbar()
    {
        List<ColumnDesign> selected = SelectedColumns();
        bool single = selected.Count == 1;
        int row = single ? _design.Columns.IndexOf(selected[0]) : -1;
        _saveButton.Enabled = _design.IsNew || IsDirty;
        _revertButton.Enabled = IsDirty;
        _undoButton.Enabled = _undo.Count > 0;
        _redoButton.Enabled = _redo.Count > 0;
        _keyButton.Enabled = selected.Count > 0;
        _deleteButton.Enabled = selected.Count > 0;
        _upButton.Enabled = _design.CanReorderColumns && single && row > 0;
        _downButton.Enabled = _design.CanReorderColumns && single && row >= 0 && row < _design.Columns.Count - 1;
        string reason = _design.CanReorderColumns ? string.Empty : " Columns of a saved table cannot be moved.";
        _upButton.ToolTipText = "Move the column up (Alt+Up)." + reason;
        _downButton.ToolTipText = "Move the column down (Alt+Down)." + reason;
        _addButton.ToolTipText = _design.CanReorderColumns ? "Add a column above the selected one (Insert)." : "Add a column at the end of the table (Insert).";
        _copyButton.Enabled = !_issues.Any(i => i.Severity == IssueSeverity.Error);
    }

    private void UpdateBanner()
    {
        _bannerState.Text = IsDirty ? "●  Unsaved changes" : _design.IsNew ? "New table" : "Saved";
    }

    private void UpdateInfoBar()
    {
        List<DesignIssue> errors = _issues.Where(i => i.Severity == IssueSeverity.Error).ToList();
        _infoBar.Visible = errors.Count > 0;
        if (errors.Count > 0)
        {
            _infoBar.Text = "⚠  " + errors[0].Message + (errors.Count > 1 ? $"   (+{errors.Count - 1} more)" : string.Empty);
        }
    }

    private void UpdateStatus()
    {
        int indexes = _design.Indexes.Count;
        int keys = _design.ForeignKeys.Count;
        _statusSummary.Text = $"{Plural(_design.Columns.Count, "column")}   |   {Plural(indexes, "index", "indexes")}   |   {Plural(keys, "relationship")}";
        _statusNote.Text = _noteText;
    }

    private static string Plural(int count, string noun, string? plural = null) => count == 1 ? $"1 {noun}" : $"{count} {plural ?? noun + "s"}";

    private void CopyScript()
    {
        try
        {
            string script = TableDesignScriptBuilder.Build(_design);
            if (script.Length == 0)
            {
                SetNote("There are no changes to script.");
                return;
            }

            Clipboard.SetText(script);
            SetNote("Script copied to the clipboard.");
        }
        catch (InvalidOperationException ex)
        {
            MessageBox.Show(this, ex.Message, "Table Designer", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
    #endregion

    #region Private Methods / Functions - Columns Grid
    private void FillTypeItems()
    {
        object[] items = TypeCatalog.All.Select(t => (object)t.DisplayNameFor(TypeCatalog.Naming)).ToArray();
        _colType.Items.Clear();
        _colType.Items.AddRange(items);

        // Rows that already exist hold their own copy of the list.
        foreach (DataGridViewRow row in _grid.Rows)
        {
            if (row.Cells[TypeColumn] is DataGridViewComboBoxCell cell)
            {
                cell.Items.Clear();
                cell.Items.AddRange(items);
            }
        }
    }

    private void RefreshGrid()
    {
        int rows = _design.Columns.Count + 1;
        if (_grid.RowCount != rows)
        {
            _grid.RowCount = rows;
        }

        _grid.Invalidate();
    }

    /// <summary>
    /// Commits the cell being edited, and adds a column typed into the empty row at the end.
    /// </summary>
    private void EndGridEdit()
    {
        if (_grid.IsCurrentCellInEditMode)
        {
            _grid.EndEdit();
        }

        AddPendingColumn();
    }

    private void SelectRow(int row, int? column)
    {
        if (row < 0 || row >= _grid.RowCount)
        {
            return;
        }

        int index = column ?? Math.Max(NameColumn, _grid.CurrentCell?.ColumnIndex ?? NameColumn);
        _grid.CurrentCell = _grid[Math.Max(NameColumn, index), row];
    }

    private static int? ColumnFor(string? property) => property switch
    {
        nameof(ColumnDesign.Name) => NameColumn,
        nameof(ColumnDesign.Type) => TypeColumn,
        nameof(ColumnDesign.Length) => LengthColumn,
        nameof(ColumnDesign.AllowNull) => NullColumn,
        nameof(ColumnDesign.Default) or nameof(ColumnDesign.Identity) or nameof(ColumnDesign.Step) or nameof(ColumnDesign.Seed) => DefaultColumn,
        nameof(ColumnDesign.Description) => DescriptionColumn,
        _ => null,
    };

    private ColumnDesign? CurrentColumn()
    {
        int row = _grid.CurrentCell?.RowIndex ?? -1;
        return row >= 0 && row < _design.Columns.Count ? _design.Columns[row] : null;
    }

    private List<ColumnDesign> SelectedColumns()
    {
        SortedSet<int> rows = [];
        foreach (DataGridViewRow row in _grid.SelectedRows)
        {
            rows.Add(row.Index);
        }

        if (rows.Count == 0)
        {
            foreach (DataGridViewCell cell in _grid.SelectedCells)
            {
                rows.Add(cell.RowIndex);
            }
        }

        if (rows.Count == 0 && _grid.CurrentCell is { } current)
        {
            rows.Add(current.RowIndex);
        }

        return rows.Where(r => r >= 0 && r < _design.Columns.Count).Select(r => _design.Columns[r]).ToList();
    }

    private bool IsChanged(ColumnDesign column)
    {
        if (_design.IsNew)
        {
            return false;
        }

        ColumnDesign? before = column.OriginalName is null ? null : _design.Original!.FindColumn(column.OriginalName);
        return before is not null
            && (!before.Name.Equals(column.Name, StringComparison.Ordinal) || !before.SameTypeAs(column) || before.AllowNull != column.AllowNull
                || before.IsPrimaryKey != column.IsPrimaryKey || !string.Equals(before.Default ?? string.Empty, column.Default ?? string.Empty, StringComparison.Ordinal)
                || !string.Equals(before.Description ?? string.Empty, column.Description ?? string.Empty, StringComparison.Ordinal));
    }

    private DesignIssue? IssueFor(ColumnDesign column, int gridColumn) =>
        _issues.FirstOrDefault(i => i.Severity == IssueSeverity.Error && ReferenceEquals(i.Target, column) && (gridColumn < 0 ? true : ColumnFor(i.Property) == gridColumn));

    private void TogglePrimaryKey()
    {
        EndGridEdit();
        List<ColumnDesign> selected = SelectedColumns();
        if (selected.Count == 0)
        {
            return;
        }

        bool alreadyTheKey = selected.Count == _design.PrimaryKeyColumns.Count() && selected.All(c => c.IsPrimaryKey);
        Edit(() => _design.SetPrimaryKey(alreadyTheKey ? [] : selected));
        SetNote(alreadyTheKey ? "Primary key removed." : "Primary key: " + string.Join(", ", _design.PrimaryKeyColumns.Select(c => c.Name)));
    }

    private void AddColumnAtSelection()
    {
        EndGridEdit();
        int row = _grid.CurrentCell?.RowIndex ?? -1;
        int? at = _design.CanReorderColumns && row >= 0 && row < _design.Columns.Count ? row : null;
        ColumnDesign? added = null;
        Edit(() => added = _design.AddColumn(_design.NewColumnName(), at));
        if (added is not null)
        {
            _tabs.SelectedTab = _columnsPage;
            _grid.Focus();
            SelectRow(_design.Columns.IndexOf(added), NameColumn);
            _grid.BeginEdit(true);
        }
    }

    private void DeleteSelectedColumns()
    {
        EndGridEdit();
        List<ColumnDesign> selected = SelectedColumns();
        if (selected.Count == 0)
        {
            return;
        }

        int first = _design.Columns.IndexOf(selected[0]);
        List<string> effects = [];
        Edit(() =>
        {
            foreach (ColumnDesign column in selected)
            {
                effects.AddRange(_design.RemoveColumn(column));
            }
        });
        SetNote(selected.Count == 1 ? $"Deleted column '{selected[0].Name}'." : $"Deleted {selected.Count} columns.");
        if (effects.Count > 0)
        {
            MessageBox.Show(this, Bullets(effects), "Table Designer", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        if (_design.Columns.Count > 0)
        {
            SelectRow(Math.Min(first, _design.Columns.Count - 1), null);
        }
    }

    private void MoveSelectedColumn(int distance)
    {
        EndGridEdit();
        List<ColumnDesign> selected = SelectedColumns();
        if (!_design.CanReorderColumns || selected.Count != 1)
        {
            return;
        }

        int from = _design.Columns.IndexOf(selected[0]);
        int to = from + distance;
        if (to < 0 || to >= _design.Columns.Count)
        {
            return;
        }

        int? gridColumn = _grid.CurrentCell?.ColumnIndex;
        Edit(() => _design.MoveColumn(from, to));
        SelectRow(to, gridColumn);
    }

    private void AddPendingColumn()
    {
        string? name = _pendingName;
        _pendingName = null;
        if (string.IsNullOrWhiteSpace(name) || IsDisposed)
        {
            return;
        }

        Edit(() => _design.AddColumn(name.Trim()));
        SelectRow(_design.Columns.Count - 1, TypeColumn);
    }

    private void SetDropRow(int row)
    {
        if (_dropRow != row)
        {
            _dropRow = row;
            _grid.Invalidate();
        }
    }

    private int DropRowAt(int clientY)
    {
        DataGridView.HitTestInfo hit = _grid.HitTest(2, Math.Clamp(clientY, _grid.ColumnHeadersHeight + 1, Math.Max(_grid.ColumnHeadersHeight + 1, _grid.ClientSize.Height - 1)));
        if (hit.RowIndex < 0)
        {
            return _design.Columns.Count;
        }

        Rectangle bounds = _grid.GetRowDisplayRectangle(hit.RowIndex, false);
        int row = clientY > bounds.Top + (bounds.Height / 2) ? hit.RowIndex + 1 : hit.RowIndex;
        return Math.Min(row, _design.Columns.Count);
    }
    #endregion

    #region Private Methods / Functions - Column Properties
    private void EditCurrent(string? property, Action<ColumnDesign> change)
    {
        if (_loading || CurrentColumn() is not { } column)
        {
            return;
        }

        Edit(() => change(column), property is null ? null : property + ":" + RuntimeHelpers.GetHashCode(column).ToString(CultureInfo.InvariantCulture));
    }

    private void RefreshProperties()
    {
        ColumnDesign? column = CurrentColumn();
        bool has = column is not null;
        _propTitle.Text = has ? $"Column: {(column!.Name.Length == 0 ? "(unnamed)" : column.Name)}" : "Column properties";
        foreach (Control control in new Control[] { _lengthBox, _maxBox, _identityBox, _seedBox, _stepBox, _defaultBox, _notesBox })
        {
            control.Enabled = has;
        }

        if (column is null)
        {
            _propHint.Text = "Select a column to see and change its properties.";
            return;
        }

        bool hasLength = column.Type.HasLength;
        SetNumber(_lengthBox, column.Length < 0 ? ColumnDesign.DefaultLength : Math.Max(1, column.Length));
        _lengthBox.Enabled = hasLength && column.Length >= 0;
        _maxBox.Enabled = hasLength;
        _maxBox.Checked = hasLength && column.Length < 0;
        _lengthLabel.Text = hasLength ? "Length" : "Length (text columns only)";

        bool identityEditable = column.Type.IsInteger && column.IsNew;
        _identityBox.Checked = column.Identity;
        _identityBox.Enabled = identityEditable;
        SetNumber(_seedBox, column.Seed);
        SetNumber(_stepBox, column.Step);
        _seedBox.Enabled = _stepBox.Enabled = identityEditable && column.Identity;

        _defaultBox.Enabled = !column.Identity;
        SetText(_defaultBox, column.Identity ? string.Empty : column.Default ?? string.Empty);
        SetText(_notesBox, column.Description ?? string.Empty);

        _propHint.Text = !column.Type.IsInteger ? "Only whole-number columns can be identities."
            : !column.IsNew ? "Identity cannot be changed on a column that is already saved."
            : column.Identity ? "An identity column numbers its own rows, so it has no default."
            : string.Empty;
        _propHint.Visible = _propHint.Text.Length > 0;
    }

    private static void SetNumber(NumericUpDown box, decimal value)
    {
        decimal clamped = Math.Clamp(value, box.Minimum, box.Maximum);
        if (box.Value != clamped)
        {
            box.Value = clamped;
        }
    }
    #endregion

    #region Private Methods / Functions - Indexes and Keys
    private void RefreshKeys()
    {
        List<ColumnDesign> keyColumns = _design.PrimaryKeyColumns.ToList();
        _pkNameBox.PlaceholderText = _design.DefaultPrimaryKeyName;
        SetText(_pkNameBox, _design.PrimaryKeyName ?? string.Empty);
        _pkNameBox.Enabled = keyColumns.Count > 0;
        _pkColumnsLabel.Text = keyColumns.Count > 0
            ? "Key columns: " + string.Join(", ", keyColumns.Select(c => c.Name))
            : "This table has no primary key. Select columns on the Columns tab and click Primary Key.";

        int selected = _indexList.SelectedIndex;
        var labels = _design.Indexes.Select(i =>
            (_issues.Any(x => x.Severity == IssueSeverity.Error && ReferenceEquals(x.Target, i)) ? "⚠ " : string.Empty)
            + (i.Name.Length == 0 ? "(unnamed)" : i.Name) + (i.IsUnique ? "  (unique)" : string.Empty)).ToList();
        if (_indexList.Items.Count != labels.Count)
        {
            _indexList.BeginUpdate();
            _indexList.Items.Clear();
            _indexList.Items.AddRange(labels.Cast<object>().ToArray());
            _indexList.EndUpdate();
        }
        else
        {
            for (int i = 0; i < labels.Count; i++)
            {
                if (!string.Equals((string)_indexList.Items[i], labels[i], StringComparison.Ordinal))
                {
                    _indexList.Items[i] = labels[i];
                }
            }
        }

        if (labels.Count > 0)
        {
            _indexList.SelectedIndex = Math.Clamp(selected, 0, labels.Count - 1);
        }

        RefreshIndexEditor();
    }

    private IndexDesign? CurrentIndex()
    {
        int index = _indexList.SelectedIndex;
        return index >= 0 && index < _design.Indexes.Count ? _design.Indexes[index] : null;
    }

    private void RefreshIndexEditor()
    {
        IndexDesign? index = CurrentIndex();
        bool has = index is not null;
        _indexRemoveButton.Enabled = has;
        _indexEmpty.Visible = !has;
        _indexNameBox.Visible = _indexUniqueBox.Visible = _indexColumns.Visible = _indexOrderLabel.Visible = has;
        foreach (Control label in _indexEditor.Controls.OfType<Label>().Where(l => l != _indexEmpty && l != _indexOrderLabel))
        {
            label.Visible = has;
        }

        if (index is null)
        {
            return;
        }

        SetText(_indexNameBox, index.Name);
        _indexUniqueBox.Checked = index.IsUnique;
        string[] names = _design.Columns.Select(c => c.Name).ToArray();
        bool same = _indexColumns.Items.Count == names.Length && names.Select((n, i) => string.Equals(n, (string)_indexColumns.Items[i], StringComparison.Ordinal)).All(x => x);
        if (!same)
        {
            _indexColumns.Items.Clear();
            _indexColumns.Items.AddRange(names.Cast<object>().ToArray());
        }

        for (int i = 0; i < names.Length; i++)
        {
            bool inIndex = index.Columns.Contains(names[i], StringComparer.OrdinalIgnoreCase);
            if (_indexColumns.GetItemChecked(i) != inIndex)
            {
                _indexColumns.SetItemChecked(i, inIndex);
            }
        }

        _indexOrderLabel.Text = index.Columns.Count == 0 ? "Check at least one column." : "Order: " + string.Join("  →  ", index.Columns);
    }

    private void AddIndex()
    {
        EndGridEdit();
        string? first = CurrentColumn()?.Name;
        int position = _design.Indexes.Count;
        Edit(() =>
        {
            var index = new IndexDesign { Name = _design.NewKeyName("IX_" + _design.Name + (first is null ? string.Empty : "_" + first)) };
            if (first is not null)
            {
                index.Columns.Add(first);
            }

            _design.Indexes.Add(index);
        });
        _indexList.SelectedIndex = position;
        _indexNameBox.Focus();
        _indexNameBox.SelectAll();
    }

    private void RemoveIndex()
    {
        int position = _indexList.SelectedIndex;
        if (CurrentIndex() is not { } index)
        {
            return;
        }

        Edit(() => _design.Indexes.Remove(index));
        SetNote($"Removed index '{index.Name}'.");
        if (_design.Indexes.Count > 0)
        {
            _indexList.SelectedIndex = Math.Min(position, _design.Indexes.Count - 1);
        }
    }

    private void EditIndex(Action<IndexDesign> change, string? property)
    {
        if (_loading || CurrentIndex() is not { } index)
        {
            return;
        }

        Edit(() => change(index), property is null ? null : property + ":" + _indexList.SelectedIndex.ToString(CultureInfo.InvariantCulture));
    }
    #endregion

    #region Private Methods / Functions - Relationships
    private IReadOnlyList<string> ParentColumnsOf(string table)
    {
        if (table.Equals(_design.Name, StringComparison.OrdinalIgnoreCase))
        {
            return _design.Columns.Select(c => c.Name).ToList();
        }

        return OtherTablesForValidation().TryGetValue(table, out IReadOnlyList<string>? columns) ? columns : [];
    }

    private List<string> ParentTableChoices(ForeignKeyDesign? key)
    {
        List<string> tables = OtherTablesForValidation().Keys.OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList();
        if (_design.Name.Length > 0 && !tables.Contains(_design.Name, StringComparer.OrdinalIgnoreCase))
        {
            tables.Insert(0, _design.Name);
        }

        if (key is not null && key.ParentTable.Length > 0 && !tables.Contains(key.ParentTable, StringComparer.OrdinalIgnoreCase))
        {
            tables.Add(key.ParentTable);
        }

        return tables;
    }

    private ForeignKeyDesign? CurrentRelationship()
    {
        int index = _relationList.SelectedIndex;
        return index >= 0 && index < _design.ForeignKeys.Count ? _design.ForeignKeys[index] : null;
    }

    private void RefreshRelationships()
    {
        int selected = _relationList.SelectedIndex;
        var labels = _design.ForeignKeys.Select(k =>
            (_issues.Any(x => x.Severity == IssueSeverity.Error && ReferenceEquals(x.Target, k)) ? "⚠ " : string.Empty)
            + (k.Name.Length == 0 ? "(unnamed)" : k.Name) + (k.ParentTable.Length == 0 ? string.Empty : "  →  " + k.ParentTable)).ToList();
        if (_relationList.Items.Count != labels.Count)
        {
            _relationList.BeginUpdate();
            _relationList.Items.Clear();
            _relationList.Items.AddRange(labels.Cast<object>().ToArray());
            _relationList.EndUpdate();
        }
        else
        {
            for (int i = 0; i < labels.Count; i++)
            {
                if (!string.Equals((string)_relationList.Items[i], labels[i], StringComparison.Ordinal))
                {
                    _relationList.Items[i] = labels[i];
                }
            }
        }

        if (labels.Count > 0)
        {
            _relationList.SelectedIndex = Math.Clamp(selected, 0, labels.Count - 1);
        }

        RefreshRelationEditor();
    }

    private void RefreshRelationEditor()
    {
        ForeignKeyDesign? key = CurrentRelationship();
        bool has = key is not null;
        _relationRemoveButton.Enabled = has;
        _relationEmpty.Visible = !has;
        foreach (Control control in _relationEditor.Controls)
        {
            if (control != _relationEmpty)
            {
                control.Visible = has;
            }
        }

        if (key is null)
        {
            return;
        }

        SetText(_relationNameBox, key.Name);
        List<string> tables = ParentTableChoices(key);
        if (!_parentBox.Items.Cast<string>().SequenceEqual(tables, StringComparer.Ordinal))
        {
            _parentBox.Items.Clear();
            _parentBox.Items.AddRange(tables.Cast<object>().ToArray());
        }

        int parentIndex = tables.FindIndex(t => t.Equals(key.ParentTable, StringComparison.OrdinalIgnoreCase));
        if (_parentBox.SelectedIndex != parentIndex)
        {
            _parentBox.SelectedIndex = parentIndex;
        }

        SelectRule(_deleteRuleBox, key.DeleteRule);
        SelectRule(_updateRuleBox, key.UpdateRule);

        UpdateMapItems(_mapOwnColumn, _design.Columns.Select(c => c.Name), key.Columns);
        UpdateMapItems(_mapParentColumn, ParentColumnsOf(key.ParentTable), key.ParentColumns);
        int pairs = Math.Max(key.Columns.Count, key.ParentColumns.Count);
        if (_mapGrid.RowCount != pairs)
        {
            _mapGrid.RowCount = pairs;
        }

        _mapGrid.Invalidate();
        _pairRemoveButton.Enabled = pairs > 0;
    }

    private static void SelectRule(ComboBox box, Rule rule)
    {
        int index = Array.FindIndex(RuleChoices, c => c.Rule == rule);
        if (box.SelectedIndex != index)
        {
            box.SelectedIndex = index;
        }
    }

    private static void UpdateMapItems(DataGridViewComboBoxColumn column, IEnumerable<string> valid, IEnumerable<string> current)
    {
        // Values that no longer exist stay in the list, so the problem shows instead of a blank cell.
        List<string> items = valid.Concat(current.Where(v => v.Length > 0)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        items.Insert(0, string.Empty);
        if (!column.Items.Cast<string>().SequenceEqual(items, StringComparer.Ordinal))
        {
            column.Items.Clear();
            column.Items.AddRange(items.Cast<object>().ToArray());
        }
    }

    private void AddRelationship()
    {
        EndGridEdit();
        string parent = ParentTableChoices(null).FirstOrDefault(t => !t.Equals(_design.Name, StringComparison.OrdinalIgnoreCase)) ?? _design.Name;
        IReadOnlyList<string> parentColumns = ParentColumnsOf(parent);
        string? own = CurrentColumn()?.Name ?? _design.Columns.FirstOrDefault()?.Name;
        string? match = own is null ? null : parentColumns.FirstOrDefault(c => c.Equals(own, StringComparison.OrdinalIgnoreCase)) ?? parentColumns.FirstOrDefault();
        int position = _design.ForeignKeys.Count;
        Edit(() =>
        {
            var key = new ForeignKeyDesign { Name = _design.NewKeyName($"FK_{_design.Name}_{parent}"), ParentTable = parent };
            if (own is not null)
            {
                key.Columns.Add(own);
                key.ParentColumns.Add(match ?? string.Empty);
            }

            _design.ForeignKeys.Add(key);
        });
        _tabs.SelectedTab = _relationsPage;
        _relationList.SelectedIndex = position;
    }

    private void RemoveRelationship()
    {
        int position = _relationList.SelectedIndex;
        if (CurrentRelationship() is not { } key)
        {
            return;
        }

        Edit(() => _design.ForeignKeys.Remove(key));
        SetNote($"Removed relationship '{key.Name}'.");
        if (_design.ForeignKeys.Count > 0)
        {
            _relationList.SelectedIndex = Math.Min(position, _design.ForeignKeys.Count - 1);
        }
    }

    private void EditRelationship(Action<ForeignKeyDesign> change, string? property)
    {
        if (_loading || CurrentRelationship() is not { } key)
        {
            return;
        }

        Edit(() => change(key), property is null ? null : property + ":" + _relationList.SelectedIndex.ToString(CultureInfo.InvariantCulture));
    }

    private void ChangeParentTable()
    {
        if (_loading || _parentBox.SelectedItem is not string table)
        {
            return;
        }

        EditRelationship(key =>
        {
            if (key.ParentTable.Equals(table, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            key.ParentTable = table;
            IReadOnlyList<string> columns = ParentColumnsOf(table);
            for (int i = 0; i < key.ParentColumns.Count; i++)
            {
                if (!columns.Contains(key.ParentColumns[i], StringComparer.OrdinalIgnoreCase))
                {
                    string? sameName = i < key.Columns.Count ? columns.FirstOrDefault(c => c.Equals(key.Columns[i], StringComparison.OrdinalIgnoreCase)) : null;
                    key.ParentColumns[i] = sameName ?? columns.FirstOrDefault() ?? string.Empty;
                }
            }
        }, null);
    }

    private void AddPair()
    {
        EditRelationship(key =>
        {
            string own = _design.Columns.Select(c => c.Name).FirstOrDefault(n => !key.Columns.Contains(n, StringComparer.OrdinalIgnoreCase))
                ?? _design.Columns.FirstOrDefault()?.Name ?? string.Empty;
            IReadOnlyList<string> parentColumns = ParentColumnsOf(key.ParentTable);
            string parent = parentColumns.FirstOrDefault(c => c.Equals(own, StringComparison.OrdinalIgnoreCase))
                ?? parentColumns.FirstOrDefault(c => !key.ParentColumns.Contains(c, StringComparer.OrdinalIgnoreCase)) ?? string.Empty;
            while (key.ParentColumns.Count < key.Columns.Count)
            {
                key.ParentColumns.Add(string.Empty);
            }

            key.Columns.Add(own);
            key.ParentColumns.Add(parent);
        }, null);
    }

    private void RemovePair()
    {
        int row = _mapGrid.CurrentCell?.RowIndex ?? _mapGrid.RowCount - 1;
        EditRelationship(key =>
        {
            if (row >= 0 && row < key.Columns.Count)
            {
                key.Columns.RemoveAt(row);
            }

            if (row >= 0 && row < key.ParentColumns.Count)
            {
                key.ParentColumns.RemoveAt(row);
            }
        }, null);
    }
    #endregion

    #region Private Event Handlers - Window
    private void HandleDisposed(object? sender, EventArgs e) => TypeCatalog.NamingChanged -= HandleNamingChanged;

    private void HandleNamingChanged(object? sender, EventArgs e)
    {
        if (IsDisposed)
        {
            return;
        }

        UpdateNamingMenu();
        EndGridEdit();
        FillTypeItems();
        _grid.Invalidate();
    }

    private void HandleTabChanged(object? sender, EventArgs e)
    {
        if (_tabs.SelectedTab == _previewPage)
        {
            _previewStale = true;
            RefreshPreview();
        }
        else if (_tabs.SelectedTab == _relationsPage)
        {
            LoadOtherTables();
            _loading = true;
            try
            {
                RefreshRelationships();
            }
            finally
            {
                _loading = false;
            }
        }

        UpdateToolbar();
    }

    private void HandleInfoBarClick(object? sender, EventArgs e)
    {
        List<DesignIssue> errors = _issues.Where(i => i.Severity == IssueSeverity.Error).ToList();
        if (errors.Count > 0)
        {
            GoToIssue(errors[_issueCursor++ % errors.Count]);
        }
    }

    private void HandleTableNameChanged(object? sender, EventArgs e)
    {
        if (_loading)
        {
            return;
        }

        string oldName = _design.Name;
        string newName = _nameBox.Text;
        Edit(() =>
        {
            _design.Name = newName;
            foreach (ForeignKeyDesign key in _design.ForeignKeys.Where(k => k.ParentTable.Equals(oldName, StringComparison.OrdinalIgnoreCase)))
            {
                key.ParentTable = newName;
            }
        }, "table-name");
    }

    private void HandleTableDescriptionChanged(object? sender, EventArgs e)
    {
        if (!_loading)
        {
            Edit(() => _design.Description = _descriptionBox.Text, "table-description");
        }
    }
    #endregion

    #region Private Event Handlers - Toolbar
    private void HandleSaveClick(object? sender, EventArgs e) => Save();

    private void HandleRevertClick(object? sender, EventArgs e) => Revert();

    private void HandleUndoClick(object? sender, EventArgs e) => Undo();

    private void HandleRedoClick(object? sender, EventArgs e) => Redo();

    private void HandleKeyClick(object? sender, EventArgs e) => TogglePrimaryKey();

    private void HandleAddColumnClick(object? sender, EventArgs e) => AddColumnAtSelection();

    private void HandleDeleteColumnClick(object? sender, EventArgs e) => DeleteSelectedColumns();

    private void HandleMoveUpClick(object? sender, EventArgs e) => MoveSelectedColumn(-1);

    private void HandleMoveDownClick(object? sender, EventArgs e) => MoveSelectedColumn(1);

    private void HandleCopyScriptClick(object? sender, EventArgs e) => CopyScript();

    private void HandleSqlNamesClick(object? sender, EventArgs e) => TypeCatalog.Naming = TypeNaming.Sql;

    private void HandleDotNetNamesClick(object? sender, EventArgs e) => TypeCatalog.Naming = TypeNaming.DotNet;
    #endregion

    #region Private Event Handlers - Columns Grid
    private void HandleGridValueNeeded(object? sender, DataGridViewCellValueEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= _design.Columns.Count)
        {
            e.Value = e.ColumnIndex == NullColumn ? false : string.Empty;
            return;
        }

        ColumnDesign column = _design.Columns[e.RowIndex];
        e.Value = e.ColumnIndex switch
        {
            NameColumn => column.Name,
            TypeColumn => column.Type.DisplayNameFor(TypeCatalog.Naming),
            LengthColumn => column.Type.HasLength ? (column.Length < 0 ? "MAX" : column.Length.ToString(CultureInfo.InvariantCulture)) : string.Empty,
            NullColumn => column.AllowNull,
            DefaultColumn => column.Identity ? $"IDENTITY({column.Seed}, {column.Step})" : column.Default ?? string.Empty,
            DescriptionColumn => column.Description ?? string.Empty,
            _ => string.Empty,
        };
    }

    private void HandleGridValuePushed(object? sender, DataGridViewCellValueEventArgs e)
    {
        if (_loading)
        {
            return;
        }

        string text = Convert.ToString(e.Value, CultureInfo.CurrentCulture) ?? string.Empty;
        if (e.RowIndex >= _design.Columns.Count)
        {
            if (e.ColumnIndex == NameColumn && !string.IsNullOrWhiteSpace(text))
            {
                _pendingName = text;
                BeginInvoke(AddPendingColumn);
            }

            return;
        }

        ColumnDesign column = _design.Columns[e.RowIndex];
        switch (e.ColumnIndex)
        {
            case NameColumn when text.Trim() != column.Name:
                Edit(() => _design.RenameColumn(column, text.Trim()));
                break;
            case TypeColumn when TypeCatalog.Find(text) is { } type && type != column.Type:
                Edit(() => column.Type = type);
                break;
            case LengthColumn when column.Type.HasLength:
                int length = text.Trim().Equals("MAX", StringComparison.OrdinalIgnoreCase) ? -1
                    : int.TryParse(text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int parsed) ? parsed : 0;
                if (length != column.Length)
                {
                    Edit(() => column.Length = length);
                }

                break;
            case NullColumn when e.Value is bool allow && allow != column.AllowNull:
                Edit(() => column.AllowNull = allow);
                break;
            case DefaultColumn when !column.Identity:
                string? value = text.Length == 0 ? null : text;
                if (value != column.Default)
                {
                    Edit(() => column.Default = value);
                }

                break;
            case DescriptionColumn:
                string? description = text.Length == 0 ? null : text;
                if (description != column.Description)
                {
                    Edit(() => column.Description = description);
                }

                break;
        }
    }

    private void HandleGridBeginEdit(object? sender, DataGridViewCellCancelEventArgs e)
    {
        if (e.RowIndex >= _design.Columns.Count)
        {
            e.Cancel = e.ColumnIndex != NameColumn;
            return;
        }

        ColumnDesign column = _design.Columns[e.RowIndex];
        e.Cancel = e.ColumnIndex switch
        {
            MarkerColumn => true,
            LengthColumn => !column.Type.HasLength,
            NullColumn => column.IsPrimaryKey || column.Identity,
            DefaultColumn => column.Identity,
            _ => false,
        };
    }

    private void HandleGridDirtyStateChanged(object? sender, EventArgs e)
    {
        if (_grid.CurrentCell is DataGridViewCheckBoxCell or DataGridViewComboBoxCell && _grid.IsCurrentCellDirty)
        {
            _grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
        }
    }

    private void HandleGridDataError(object? sender, DataGridViewDataErrorEventArgs e) => e.ThrowException = false;

    private void HandleGridEditingControlShowing(object? sender, DataGridViewEditingControlShowingEventArgs e)
    {
        if (e.Control is ComboBox combo)
        {
            combo.DropDownStyle = ComboBoxStyle.DropDownList;
        }
    }

    private void HandleGridCurrentCellChanged(object? sender, EventArgs e)
    {
        if (_loading)
        {
            return;
        }

        _loading = true;
        try
        {
            RefreshProperties();
        }
        finally
        {
            _loading = false;
        }

        UpdateToolbar();
    }

    private void HandleGridSelectionChanged(object? sender, EventArgs e)
    {
        if (!_loading)
        {
            UpdateToolbar();
        }
    }

    private void HandleGridToolTip(object? sender, DataGridViewCellToolTipTextNeededEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= _design.Columns.Count)
        {
            return;
        }

        ColumnDesign column = _design.Columns[e.RowIndex];
        DesignIssue? issue = IssueFor(column, e.ColumnIndex == MarkerColumn ? -1 : e.ColumnIndex);
        if (issue is not null)
        {
            e.ToolTipText = issue.Message;
        }
        else if (e.ColumnIndex == MarkerColumn)
        {
            List<string> parts = [];
            if (column.IsPrimaryKey)
            {
                parts.Add("Primary key");
            }

            if (column.IsNew && !_design.IsNew)
            {
                parts.Add("New column");
            }
            else if (IsChanged(column))
            {
                parts.Add("Changed since the last save");
            }

            e.ToolTipText = string.Join(" · ", parts);
        }
        else if (e.ColumnIndex == LengthColumn && !column.Type.HasLength)
        {
            e.ToolTipText = "Only text columns have a length.";
        }
        else if (e.ColumnIndex == NullColumn && (column.IsPrimaryKey || column.Identity))
        {
            e.ToolTipText = "Primary key and identity columns cannot be null.";
        }
    }

    private void HandleGridCellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= _design.Columns.Count || e.ColumnIndex < 0)
        {
            return;
        }

        ColumnDesign column = _design.Columns[e.RowIndex];
        DataGridViewCellStyle style = e.CellStyle!;
        if (IssueFor(column, e.ColumnIndex) is not null)
        {
            style.ForeColor = DesignerTheme.Problem;
            style.BackColor = Color.FromArgb(253, 236, 236);
            style.SelectionForeColor = DesignerTheme.Problem;
        }
        else if ((e.ColumnIndex == LengthColumn && !column.Type.HasLength) || (e.ColumnIndex == NullColumn && (column.IsPrimaryKey || column.Identity)))
        {
            style.BackColor = SystemColors.Control;
            style.ForeColor = SystemColors.GrayText;
        }
        else if (e.ColumnIndex == DefaultColumn && column.Identity)
        {
            style.ForeColor = SystemColors.GrayText;
            style.Font = DesignerTheme.HintFont;
        }
        else if (e.ColumnIndex == NameColumn && column.IsPrimaryKey)
        {
            style.Font = DesignerTheme.BoldFont;
        }
    }

    private void HandleGridCellPainting(object? sender, DataGridViewCellPaintingEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex < 0)
        {
            return;
        }

        Graphics g = e.Graphics!;
        if (e.RowIndex >= _design.Columns.Count)
        {
            e.Paint(e.ClipBounds, DataGridViewPaintParts.Background | DataGridViewPaintParts.Border);
            if (e.ColumnIndex == NameColumn && !(_grid.IsCurrentCellInEditMode && _grid.CurrentCell == _grid[e.ColumnIndex, e.RowIndex]))
            {
                TextRenderer.DrawText(g, "Click here to add a column", DesignerTheme.HintFont, Rectangle.Inflate(e.CellBounds, -8, 0),
                    SystemColors.GrayText, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
            }

            e.Handled = true;
            return;
        }

        if (e.ColumnIndex != MarkerColumn)
        {
            return;
        }

        ColumnDesign column = _design.Columns[e.RowIndex];
        e.Paint(e.ClipBounds, DataGridViewPaintParts.All & ~DataGridViewPaintParts.ContentForeground);
        Rectangle bounds = e.CellBounds;
        if (column.IsNew && !_design.IsNew)
        {
            using var bar = new SolidBrush(DesignerTheme.Added);
            g.FillRectangle(bar, bounds.Left, bounds.Top + 1, 4, bounds.Height - 2);
        }
        else if (IsChanged(column))
        {
            using var bar = new SolidBrush(DesignerTheme.Changed);
            g.FillRectangle(bar, bounds.Left, bounds.Top + 1, 4, bounds.Height - 2);
        }

        bool problem = IssueFor(column, -1) is not null;
        if (column.IsPrimaryKey)
        {
            DesignerTheme.DrawKey(g, new Rectangle(bounds.Left + 8, bounds.Top + ((bounds.Height - 16) / 2), 16, 16), DesignerTheme.KeyColor);
        }

        if (problem)
        {
            using var dot = new SolidBrush(DesignerTheme.Problem);
            g.FillEllipse(dot, bounds.Right - 14, bounds.Top + ((bounds.Height - 8) / 2), 8, 8);
        }

        e.Handled = true;
    }

    private void HandleGridPaint(object? sender, PaintEventArgs e)
    {
        if (_dropRow < 0)
        {
            return;
        }

        int y = _dropRow < _grid.RowCount ? _grid.GetRowDisplayRectangle(_dropRow, false).Top : _grid.GetRowDisplayRectangle(_grid.RowCount - 1, false).Top;
        using var pen = new Pen(DesignerTheme.Accent, 3);
        e.Graphics.DrawLine(pen, 0, y, _grid.ClientSize.Width, y);
    }

    private void HandleGridKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Alt && e.KeyCode is Keys.Up or Keys.Down)
        {
            MoveSelectedColumn(e.KeyCode == Keys.Up ? -1 : 1);
            e.Handled = true;
        }
        else if (!_grid.IsCurrentCellInEditMode && e.KeyCode == Keys.Delete)
        {
            DeleteSelectedColumns();
            e.Handled = true;
        }
        else if (!_grid.IsCurrentCellInEditMode && e.KeyCode == Keys.Insert)
        {
            AddColumnAtSelection();
            e.Handled = true;
        }
    }

    private void HandleGridMouseDown(object? sender, MouseEventArgs e)
    {
        DataGridView.HitTestInfo hit = _grid.HitTest(e.X, e.Y);
        _dragRow = e.Button == MouseButtons.Left && hit.Type == DataGridViewHitTestType.RowHeader && hit.RowIndex >= 0 && hit.RowIndex < _design.Columns.Count
            && _design.CanReorderColumns ? hit.RowIndex : -1;
        _dragOrigin = e.Location;
    }

    private void HandleGridMouseMove(object? sender, MouseEventArgs e)
    {
        if (_dragRow < 0 || e.Button != MouseButtons.Left)
        {
            return;
        }

        Size threshold = SystemInformation.DragSize;
        if (Math.Abs(e.X - _dragOrigin.X) < threshold.Width && Math.Abs(e.Y - _dragOrigin.Y) < threshold.Height)
        {
            return;
        }

        int row = _dragRow;
        _dragRow = -1;
        EndGridEdit();
        var data = new DataObject();
        data.SetData(DragFormat, row.ToString(CultureInfo.InvariantCulture));
        _dragRow = row;
        try
        {
            _grid.DoDragDrop(data, DragDropEffects.Move);
        }
        finally
        {
            _dragRow = -1;
            SetDropRow(-1);
        }
    }

    private void HandleGridDragOver(object? sender, DragEventArgs e)
    {
        if (_dragRow < 0 || !_design.CanReorderColumns || e.Data?.GetDataPresent(DragFormat) != true)
        {
            e.Effect = DragDropEffects.None;
            return;
        }

        e.Effect = DragDropEffects.Move;
        SetDropRow(DropRowAt(_grid.PointToClient(new Point(e.X, e.Y)).Y));
    }

    private void HandleGridDragLeave(object? sender, EventArgs e) => SetDropRow(-1);

    private void HandleGridDragDrop(object? sender, DragEventArgs e)
    {
        int from = _dragRow;
        int to = _dropRow;
        SetDropRow(-1);
        if (from < 0 || to < 0 || !_design.CanReorderColumns)
        {
            return;
        }

        if (to > from)
        {
            to--;
        }

        if (to != from)
        {
            Edit(() => _design.MoveColumn(from, to));
            SelectRow(to, null);
        }
    }
    #endregion

    #region Private Event Handlers - Column Properties
    private void HandleLengthChanged(object? sender, EventArgs e) =>
        EditCurrent("length", c => c.Length = (int)_lengthBox.Value);

    private void HandleMaxChanged(object? sender, EventArgs e) =>
        EditCurrent(null, c => c.Length = _maxBox.Checked ? -1 : (int)_lengthBox.Value);

    private void HandleIdentityChanged(object? sender, EventArgs e) =>
        EditCurrent(null, c => c.Identity = _identityBox.Checked);

    private void HandleSeedChanged(object? sender, EventArgs e) =>
        EditCurrent("seed", c => c.Seed = (long)_seedBox.Value);

    private void HandleStepChanged(object? sender, EventArgs e) =>
        EditCurrent("step", c => c.Step = (long)_stepBox.Value);

    private void HandleDefaultChanged(object? sender, EventArgs e) =>
        EditCurrent("default", c => c.Default = _defaultBox.Text.Length == 0 ? null : _defaultBox.Text);

    private void HandleNotesChanged(object? sender, EventArgs e) =>
        EditCurrent("notes", c => c.Description = _notesBox.Text.Length == 0 ? null : _notesBox.Text);
    #endregion

    #region Private Event Handlers - Indexes and Keys
    private void HandlePkNameChanged(object? sender, EventArgs e) =>
        Edit(() => _design.PrimaryKeyName = _pkNameBox.Text.Length == 0 ? null : _pkNameBox.Text, "pk-name");

    private void HandleIndexListChanged(object? sender, EventArgs e)
    {
        if (_loading)
        {
            return;
        }

        _loading = true;
        try
        {
            RefreshIndexEditor();
        }
        finally
        {
            _loading = false;
        }
    }

    private void HandleAddIndexClick(object? sender, EventArgs e) => AddIndex();

    private void HandleRemoveIndexClick(object? sender, EventArgs e) => RemoveIndex();

    private void HandleIndexNameChanged(object? sender, EventArgs e) =>
        EditIndex(i => i.Name = _indexNameBox.Text, "index-name");

    private void HandleIndexUniqueChanged(object? sender, EventArgs e) =>
        EditIndex(i => i.IsUnique = _indexUniqueBox.Checked, null);

    private void HandleIndexColumnCheck(object? sender, ItemCheckEventArgs e)
    {
        if (_loading || CurrentIndex() is not { } index || e.Index < 0 || e.Index >= _indexColumns.Items.Count)
        {
            return;
        }

        string name = (string)_indexColumns.Items[e.Index]!;
        bool isChecked = e.NewValue == CheckState.Checked;
        // The list cannot be changed from inside its own check event.
        BeginInvoke(() => Edit(() =>
        {
            if (isChecked)
            {
                if (!index.Columns.Contains(name, StringComparer.OrdinalIgnoreCase))
                {
                    index.Columns.Add(name);
                }
            }
            else
            {
                index.Columns.RemoveAll(c => c.Equals(name, StringComparison.OrdinalIgnoreCase));
            }
        }));
    }
    #endregion

    #region Private Event Handlers - Relationships
    private void HandleRelationListChanged(object? sender, EventArgs e)
    {
        if (_loading)
        {
            return;
        }

        _loading = true;
        try
        {
            RefreshRelationEditor();
        }
        finally
        {
            _loading = false;
        }
    }

    private void HandleAddRelationClick(object? sender, EventArgs e) => AddRelationship();

    private void HandleRemoveRelationClick(object? sender, EventArgs e) => RemoveRelationship();

    private void HandleRelationNameChanged(object? sender, EventArgs e) =>
        EditRelationship(k => k.Name = _relationNameBox.Text, "relation-name");

    private void HandleParentChanged(object? sender, EventArgs e) => ChangeParentTable();

    private void HandleDeleteRuleChanged(object? sender, EventArgs e) =>
        EditRelationship(k => k.DeleteRule = ((RuleChoice)_deleteRuleBox.SelectedItem!).Rule, null);

    private void HandleUpdateRuleChanged(object? sender, EventArgs e) =>
        EditRelationship(k => k.UpdateRule = ((RuleChoice)_updateRuleBox.SelectedItem!).Rule, null);

    private void HandleAddPairClick(object? sender, EventArgs e) => AddPair();

    private void HandleRemovePairClick(object? sender, EventArgs e) => RemovePair();

    private void HandleMapDirtyStateChanged(object? sender, EventArgs e)
    {
        if (_mapGrid.IsCurrentCellDirty)
        {
            _mapGrid.CommitEdit(DataGridViewDataErrorContexts.Commit);
        }
    }

    private void HandleMapValueNeeded(object? sender, DataGridViewCellValueEventArgs e)
    {
        ForeignKeyDesign? key = CurrentRelationship();
        List<string>? list = key is null ? null : e.ColumnIndex == 0 ? key.Columns : key.ParentColumns;
        e.Value = list is not null && e.RowIndex >= 0 && e.RowIndex < list.Count ? list[e.RowIndex] : string.Empty;
    }

    private void HandleMapValuePushed(object? sender, DataGridViewCellValueEventArgs e)
    {
        string text = Convert.ToString(e.Value, CultureInfo.CurrentCulture) ?? string.Empty;
        int row = e.RowIndex;
        bool own = e.ColumnIndex == 0;
        EditRelationship(key =>
        {
            List<string> list = own ? key.Columns : key.ParentColumns;
            while (list.Count <= row)
            {
                list.Add(string.Empty);
            }

            list[row] = text;
        }, null);
    }
    #endregion
}
