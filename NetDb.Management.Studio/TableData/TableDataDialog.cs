using System.Text.RegularExpressions;
using NetDb.Management.Studio.Controls;
using NetDb.Management.Studio.TableDesigner;
using Provident.Foundations.Common;
using Provident.Foundations.NetDb;

namespace NetDb.Management.Studio.TableData;

/// <summary>
/// An MDI document in which the rows of a table are shown, and can be added, changed and deleted, in a grid.
/// </summary>
/// <remarks>
/// A row is saved to the database when the user moves to another row, or presses Save. A row that the table refuses
/// stays in the grid, marked with the reason, so it can be fixed or reverted; nothing the user typed is lost.
/// The grid runs in virtual mode over the list of rows, so tables of many thousands of rows stay quick.
/// </remarks>
internal sealed partial class TableDataDialog : Form
{
    #region Public Events
    /// <summary>
    /// Occurs when the rows shown, the pending changes or the editing mode change.
    /// </summary>
    public event EventHandler? StateChanged;
    #endregion

    #region Private Member Declarations
    private static readonly Regex LinePrefix = new(@"^Line \d+:\s*", RegexOptions.Compiled);
    private static readonly Color NewRowColor = Color.FromArgb(236, 248, 238);
    private static readonly Color ChangedRowColor = Color.FromArgb(255, 245, 220);
    private static readonly Color ErrorRowColor = Color.FromArgb(253, 236, 236);
    private static readonly Color ReadOnlyColumnColor = Color.FromArgb(246, 246, 246);
    private readonly List<Image> _images = [];
    private readonly Database _database;
    private TableDataStore _store;
    private List<RowItem> _rows = [];
    private long _totalRows;
    private int _limit;
    private bool _editing;
    private bool _committing;
    private bool _syncQueued;
    private int _sortColumn = -1;
    private bool _sortAscending = true;
    private int _errorCursor;
    private string _noteText = string.Empty;
    private string _columnSignature = string.Empty;
    #endregion

    #region Constructor / Dispose Methods
    /// <summary>
    /// Initializes a new data grid window.
    /// </summary>
    /// <param name="database">The database that holds the table.</param>
    /// <param name="tableName">The table's name.</param>
    /// <param name="editing">True to start with editing turned on.</param>
    /// <param name="limit">The most rows to show.</param>
    /// <exception cref="InvalidOperationException">The table does not exist.</exception>
    public TableDataDialog(Database database, string tableName, bool editing, int limit)
    {
        _database = database;
        _store = new TableDataStore(database, tableName);
        _editing = editing;
        _limit = limit;
        InitializeComponent();
        ApplyRuntimeSettings();
        BuildColumns();
        LoadRows();
        ApplyEditing();
        UpdateState();
    }
    #endregion

    #region Public Properties
    /// <summary>
    /// Gets the table's name.
    /// </summary>
    public string TableName => _store.TableName;

    /// <summary>
    /// Gets a value indicating whether rows can be changed.
    /// </summary>
    public bool IsEditing => _editing;

    /// <summary>
    /// Gets the number of rows that are changed or added but not saved.
    /// </summary>
    public int PendingCount => _rows.Count(r => r.IsDirty);

    /// <summary>
    /// Gets the number of rows shown.
    /// </summary>
    public int RowsShown => _rows.Count;
    #endregion

    #region Public Methods / Functions
    /// <summary>
    /// Turns editing on or off.
    /// </summary>
    /// <param name="on">True to allow changes.</param>
    /// <returns>True when the mode is now as asked; false when unsaved rows stopped editing from being turned off.</returns>
    public bool SetEditing(bool on)
    {
        if (on == _editing)
        {
            return true;
        }

        if (!on && !ResolvePendingRows("turn editing off"))
        {
            UpdateState();
            return false;
        }

        _editing = on;
        ApplyEditing();
        UpdateState();
        return true;
    }

    /// <summary>
    /// Reads the rows again.
    /// </summary>
    /// <param name="newLimit">A new row limit, or null to keep the current one.</param>
    /// <returns>True when the rows were read; false when the user chose to keep their unsaved rows.</returns>
    public bool Reload(int? newLimit = null)
    {
        if (!ResolvePendingRows("refresh"))
        {
            return false;
        }

        if (newLimit is { } limit)
        {
            _limit = limit;
        }

        LoadRows();
        ApplyEditing();
        UpdateState();
        return true;
    }

    /// <summary>
    /// Saves every row that is waiting to be saved.
    /// </summary>
    /// <returns>True when nothing is left waiting.</returns>
    public bool SaveRows()
    {
        if (!_editing)
        {
            return true;
        }

        EndGridEdit();
        foreach (RowItem item in _rows.Where(r => r.IsDirty).ToList())
        {
            CommitRow(item);
        }

        int failed = _rows.Count(r => r.Error is not null);
        SetNote(failed > 0 ? string.Empty : "Saved.");
        UpdateState();
        if (failed > 0)
        {
            GoToError();
        }

        return failed == 0 && PendingCount == 0;
    }

    /// <summary>
    /// Moves to the empty row at the end of the grid and starts typing in it.
    /// </summary>
    public void AddRow()
    {
        if (!_editing)
        {
            return;
        }

        EndGridEdit();
        SyncRowCount();
        int column = FirstEditableColumn();
        if (column < 0)
        {
            SetNote("This table has no column that can be typed into.");
            return;
        }

        _grid.CurrentCell = _grid[column, _rows.Count];
        _grid.BeginEdit(true);
    }

    /// <summary>
    /// Deletes the selected rows, after asking.
    /// </summary>
    /// <returns>True when rows were deleted.</returns>
    public bool DeleteSelection()
    {
        if (!_editing)
        {
            return false;
        }

        EndGridEdit();
        List<int> indexes = _grid.SelectedRows.Cast<DataGridViewRow>().Select(r => r.Index).Where(i => i < _rows.Count).Order().ToList();
        if (indexes.Count == 0)
        {
            SetNote("Click a row's header at the left to select the row, then delete it.");
            return false;
        }

        List<RowItem> items = indexes.Select(i => _rows[i]).ToList();
        List<RowItem> saved = items.Where(i => !i.IsNew).ToList();
        if (saved.Count > 0 && MessageBox.Show(this, $"Delete {(saved.Count == 1 ? "this row" : $"these {saved.Count:N0} rows")} from '{_store.TableName}'?\r\n\r\nThis cannot be undone.",
            "Delete Rows", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
        {
            return false;
        }

        try
        {
            UseWaitCursor = true;
            if (saved.Count > 0)
            {
                _store.Delete(saved.Select(i => i.Stored!).ToList());
            }
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            MessageBox.Show(this, $"The rows were not deleted.\r\n\r\n{Clean(ex.Message)}", "Delete Rows", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
        finally
        {
            UseWaitCursor = false;
        }

        _totalRows = Math.Max(0, _totalRows - saved.Count);
        _rows.RemoveAll(items.Contains);
        SyncRowCount();
        _grid.Invalidate();
        if (_rows.Count > 0)
        {
            _grid.CurrentCell = _grid[Math.Max(0, FirstEditableColumn()), Math.Min(indexes[0], _rows.Count - 1)];
        }

        SetNote(saved.Count == 1 ? "Row deleted." : $"{saved.Count:N0} rows deleted.");
        UpdateState();
        return true;
    }

    /// <summary>
    /// Puts the current row back as it is saved, or removes it when it was never saved.
    /// </summary>
    public void RevertCurrentRow()
    {
        if (!_editing)
        {
            return;
        }

        _grid.CancelEdit();
        if (_grid.CurrentCell is not { } cell || cell.RowIndex >= _rows.Count)
        {
            return;
        }

        Revert(_rows[cell.RowIndex]);
        SetNote("Row reverted.");
        UpdateState();
    }

    /// <summary>
    /// Sets the selected cells to NULL, and saves their rows.
    /// </summary>
    public void SetSelectionToNull()
    {
        if (!_editing)
        {
            return;
        }

        EndGridEdit();
        var touched = new HashSet<RowItem>();
        int skipped = 0;
        foreach (DataGridViewCell cell in _grid.SelectedCells)
        {
            if (cell.RowIndex >= _rows.Count)
            {
                continue;
            }

            TableDataColumn column = _store.Columns[cell.ColumnIndex];
            if (!column.IsEditable || !column.AllowNull)
            {
                skipped++;
                continue;
            }

            RowItem item = _rows[cell.RowIndex];
            if (item.Values[cell.ColumnIndex] is not null)
            {
                item.Values[cell.ColumnIndex] = null;
                item.IsDirty = true;
                touched.Add(item);
            }
        }

        foreach (RowItem item in touched)
        {
            CommitRow(item);
        }

        _grid.Invalidate();
        SetNote(skipped > 0 ? $"{skipped} cell(s) were left alone because they cannot hold NULL or cannot be edited." : string.Empty);
        UpdateState();
    }
    #endregion

    #region Protected Method Overrides
    /// <summary>
    /// Offers to save or discard unsaved rows before the window closes.
    /// </summary>
    /// <param name="e">The event data.</param>
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!e.Cancel && _editing && !ResolvePendingRows("close this window"))
        {
            e.Cancel = true;
        }

        base.OnFormClosing(e);
    }

    /// <summary>
    /// Handles the window's keyboard shortcuts.
    /// </summary>
    /// <param name="msg">The window message.</param>
    /// <param name="keyData">The key pressed.</param>
    /// <returns>True when the key was handled.</returns>
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        bool typing = _grid.IsCurrentCellInEditMode;
        switch (keyData)
        {
            case Keys.Control | Keys.S:
                SaveRows();
                return true;
            case Keys.F5:
                Reload();
                return true;
            case Keys.Insert when _editing && !typing:
                AddRow();
                return true;
            case Keys.Delete when _editing && !typing && _grid.Focused:
                if (_grid.SelectedRows.Count > 0)
                {
                    DeleteSelection();
                }
                else
                {
                    SetSelectionToNull();
                }

                return true;
            case Keys.Control | Keys.D0 when _editing:
                SetSelectionToNull();
                return true;
            default:
                return base.ProcessCmdKey(ref msg, keyData);
        }
    }
    #endregion

    #region Private Methods / Functions
    private void LoadRows()
    {
        try
        {
            _store = new TableDataStore(_database, _store.TableName);
        }
        catch (InvalidOperationException ex)
        {
            _rows = [];
            _totalRows = 0;
            _editing = false;
            SyncRowCount();
            SetNote(Clean(ex.Message));
            return;
        }

        BuildColumns();
        TableDataPage page = _store.Load(_limit);
        _rows = page.Rows.Select(r => new RowItem((object?[])r.Clone(), r)).ToList();
        _totalRows = page.TotalRows;
        if (_sortColumn >= _store.Columns.Count)
        {
            _sortColumn = -1;
        }

        if (_sortColumn >= 0)
        {
            ApplySort();
        }

        _errorCursor = 0;
        SyncRowCount();
        _grid.Invalidate();
    }

    private void BuildColumns()
    {
        string signature = string.Join("|", _store.Columns.Select(c => $"{c.Name}:{c.ClrType.Name}:{c.IsEditable}:{c.AllowNull}"));
        if (signature == _columnSignature)
        {
            return;
        }

        _columnSignature = signature;
        _grid.Columns.Clear();
        foreach (TableDataColumn column in _store.Columns)
        {
            DataGridViewColumn gridColumn = column.ClrType == typeof(bool)
                ? new DataGridViewCheckBoxColumn { ThreeState = column.AllowNull }
                : new DataGridViewTextBoxColumn { ValueType = column.ClrType };
            gridColumn.Name = column.Name;
            gridColumn.HeaderText = column.Name;
            gridColumn.ToolTipText = column.Summary;
            gridColumn.SortMode = DataGridViewColumnSortMode.Programmatic;
            gridColumn.Width = WidthFor(column);
            gridColumn.MinimumWidth = 50;
            gridColumn.DefaultCellStyle.Alignment = column.ClrType == typeof(bool) ? DataGridViewContentAlignment.MiddleCenter
                : IsNumeric(column.ClrType) ? DataGridViewContentAlignment.MiddleRight : DataGridViewContentAlignment.MiddleLeft;
            if (column.IsPrimaryKey)
            {
                gridColumn.HeaderCell.Style.ForeColor = DesignerTheme.KeyColor;
            }

            _grid.Columns.Add(gridColumn);
        }

        _sortColumn = -1;
    }

    private void ApplyEditing()
    {
        for (int i = 0; i < _grid.Columns.Count && i < _store.Columns.Count; i++)
        {
            _grid.Columns[i].ReadOnly = !_editing || !_store.Columns[i].IsEditable;
        }

        SyncRowCount();
        _grid.Invalidate();
    }

    private void SyncRowCount()
    {
        int wanted = _rows.Count + (_editing ? 1 : 0);
        if (_grid.RowCount != wanted)
        {
            _grid.RowCount = wanted;
        }
    }

    private void QueueRowCountSync()
    {
        if (_syncQueued || !IsHandleCreated)
        {
            return;
        }

        _syncQueued = true;
        BeginInvoke(() =>
        {
            _syncQueued = false;
            if (!IsDisposed)
            {
                SyncRowCount();
                UpdateState();
            }
        });
    }

    private bool EndGridEdit()
    {
        bool ended = _grid.EndEdit();
        if (ended && _grid.CurrentCell is { } cell && cell.RowIndex >= 0 && cell.RowIndex < _rows.Count && _rows[cell.RowIndex].IsDirty)
        {
            CommitRow(_rows[cell.RowIndex]);
        }

        return ended;
    }

    private bool CommitRow(RowItem item)
    {
        if (_committing || !_rows.Contains(item))
        {
            return false;
        }

        _committing = true;
        try
        {
            if (item.IsNew && item.Values.All(v => v is null))
            {
                _rows.Remove(item);
                SyncRowCount();
                _grid.Invalidate();
                return true;
            }

            bool wasNew = item.IsNew;
            object?[] stored = wasNew ? _store.Insert(item.Values) : _store.Update(item.Stored!, item.Values);
            item.Stored = stored;
            item.Values = (object?[])stored.Clone();
            item.IsDirty = false;
            item.Error = null;
            if (wasNew)
            {
                _totalRows++;
            }

            return true;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            item.Error = Clean(ex.Message);
            return false;
        }
        finally
        {
            _committing = false;
            int index = _rows.IndexOf(item);
            if (index >= 0 && index < _grid.RowCount)
            {
                _grid.InvalidateRow(index);
            }

            UpdateState();
        }
    }

    private void Revert(RowItem item)
    {
        if (item.IsNew)
        {
            _rows.Remove(item);
            SyncRowCount();
        }
        else
        {
            item.Values = (object?[])item.Stored!.Clone();
            item.IsDirty = false;
            item.Error = null;
        }

        _grid.Invalidate();
    }

    /// <summary>
    /// Deals with rows that are changed but not saved before the grid is refreshed, switched to read only or closed.
    /// </summary>
    /// <param name="action">What the user is about to do, for the question.</param>
    /// <returns>True when nothing is left unsaved; false when the user chose to keep working.</returns>
    private bool ResolvePendingRows(string action)
    {
        if (!_editing)
        {
            return true;
        }

        if (!EndGridEdit())
        {
            return false;
        }

        foreach (RowItem item in _rows.Where(r => r.IsDirty).ToList())
        {
            CommitRow(item);
        }

        List<RowItem> unsaved = _rows.Where(r => r.IsDirty).ToList();
        if (unsaved.Count == 0)
        {
            return true;
        }

        DialogResult answer = MessageBox.Show(this,
            $"{(unsaved.Count == 1 ? "1 row cannot" : $"{unsaved.Count:N0} rows cannot")} be saved:\r\n\r\n•  {unsaved[0].Error}\r\n\r\nDo you want to discard {(unsaved.Count == 1 ? "it" : "them")} and {action}?",
            "Table Data", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
        if (answer != DialogResult.Yes)
        {
            GoToError();
            return false;
        }

        foreach (RowItem item in unsaved)
        {
            Revert(item);
        }

        return true;
    }

    private void GoToError()
    {
        List<RowItem> failed = _rows.Where(r => r.Error is not null).ToList();
        if (failed.Count == 0)
        {
            return;
        }

        int row = _rows.IndexOf(failed[_errorCursor++ % failed.Count]);
        int column = Math.Max(0, FirstEditableColumn());
        _grid.CurrentCell = _grid[column, row];
        _grid.FirstDisplayedScrollingRowIndex = Math.Max(0, row - 2);
        _grid.ClearSelection();
        _grid.Rows[row].Selected = true;
    }

    private int FirstEditableColumn() => _store.Columns.ToList().FindIndex(c => c.IsEditable);

    private void SetNote(string note)
    {
        _noteText = note;
        UpdateStatus();
    }

    private void ApplySort()
    {
        int column = _sortColumn;
        Comparison<object?> compare = CompareValues;
        _rows = (_sortAscending
            ? _rows.OrderBy(r => r.Values[column], Comparer<object?>.Create(compare))
            : _rows.OrderByDescending(r => r.Values[column], Comparer<object?>.Create(compare))).ToList();
        foreach (DataGridViewColumn gridColumn in _grid.Columns)
        {
            gridColumn.HeaderCell.SortGlyphDirection = gridColumn.Index == column
                ? (_sortAscending ? SortOrder.Ascending : SortOrder.Descending)
                : SortOrder.None;
        }
    }

    private static int CompareValues(object? left, object? right)
    {
        if (left is null || right is null)
        {
            return left is null ? (right is null ? 0 : -1) : 1;
        }

        return left is string a && right is string b
            ? string.Compare(a, b, StringComparison.OrdinalIgnoreCase)
            : left is IComparable comparable && left.GetType() == right.GetType() ? comparable.CompareTo(right) : 0;
    }

    private static string Clean(string message) => LinePrefix.Replace(message, string.Empty);

    private static bool IsNumeric(Type type) =>
        type == typeof(int) || type == typeof(long) || type == typeof(short) || type == typeof(byte)
        || type == typeof(decimal) || type == typeof(float) || type == typeof(double);

    private static int WidthFor(TableDataColumn column)
    {
        Type type = column.ClrType;
        return type == typeof(string) ? Math.Clamp(column.MaxLength > 0 ? (column.MaxLength * 8) + 24 : 220, 110, 300)
            : type == typeof(bool) ? 80
            : type == typeof(Guid) ? 290
            : type == typeof(DateTime) ? 180
            : type == typeof(DateOnly) ? 120
            : type == typeof(Time) ? 100
            : 110;
    }
    #endregion

    #region Runtime Settings
    /// <summary>
    /// Applies the settings that cannot be made in InitializeComponent: the toolbar's drawn glyphs.
    /// </summary>
    private void ApplyRuntimeSettings()
    {
        _toolbar.Renderer = StudioToolStripRenderer.Instance;
        Color ink = SystemColors.ControlText;
        _refreshButton.Image = Glyph("\uE72C", ink);
        _editButton.Image = Glyph("\uE70F", ink);
        _addButton.Image = Glyph("\uE710", ink);
        _deleteButton.Image = Glyph("\uE74D", DesignerTheme.Problem);
        _saveButton.Image = Glyph("\uE74E", DesignerTheme.Accent);
        _revertButton.Image = Glyph("\uE777", ink);
        _nullButton.Image = Glyph("\uE894", ink);
        _limitButton.Image = Glyph("\uE8FD", ink);
        Disposed += HandleDisposed;
    }

    private Image Glyph(string glyph, Color color)
    {
        Bitmap image = DesignerTheme.GlyphImage(glyph, color);
        _images.Add(image);
        return image;
    }
    #endregion

    #region Display Updates
    private void UpdateState()
    {
        if (_grid is null || IsDisposed)
        {
            return;
        }

        UpdateToolbar();
        UpdateBanner();
        UpdateInfoBar();
        UpdateStatus();
        Text = (_editing ? "Edit rows: " : "Rows: ") + _store.TableName + (PendingCount > 0 ? " *" : string.Empty);
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    private void UpdateToolbar()
    {
        if (_toolbar is null)
        {
            return;
        }

        int pending = PendingCount;
        bool onSavedOrDirtyRow = _grid.CurrentCell is { } cell && cell.RowIndex >= 0 && cell.RowIndex < _rows.Count
            && (_rows[cell.RowIndex].IsDirty || _rows[cell.RowIndex].IsNew);
        _editButton.Checked = _editing;
        _editButton.Text = _editing ? "Editing" : "Edit";
        _addButton.Enabled = _editing;
        _deleteButton.Enabled = _editing && _grid.SelectedRows.Count > 0;
        _saveButton.Enabled = _editing && pending > 0;
        _revertButton.Enabled = _editing && onSavedOrDirtyRow;
        _nullButton.Enabled = _editing && _grid.SelectedCells.Count > 0;
        foreach (ToolStripMenuItem item in _limitButton.DropDownItems.OfType<ToolStripMenuItem>())
        {
            item.Checked = item.Tag is int limit && limit == _limit;
        }

        _limitButton.Text = $"Up to {_limit:N0} rows";
    }

    private void UpdateBanner()
    {
        int pending = PendingCount;
        _bannerTitle.Text = "Table Data  —  " + _store.TableName;
        _bannerState.Text = pending > 0 ? $"●  {pending:N0} unsaved {(pending == 1 ? "row" : "rows")}" : _editing ? "Editing" : "Read only";
    }

    private void UpdateInfoBar()
    {
        List<RowItem> failed = _rows.Where(r => r.Error is not null).ToList();
        _infoBar.Visible = failed.Count > 0;
        if (failed.Count > 0)
        {
            _infoBar.Text = "⚠  " + failed[0].Error + (failed.Count > 1 ? $"   (+{failed.Count - 1} more rows)" : string.Empty);
        }
    }

    private void UpdateStatus()
    {
        string shown = _rows.Count == _totalRows ? $"{_totalRows:N0} {(_totalRows == 1 ? "row" : "rows")}" : $"{_rows.Count:N0} of {_totalRows:N0} rows shown";
        string keys = _store.HasKey ? "primary key" : "no primary key";
        _statusSummary.Text = $"{shown}   |   {_store.Columns.Count} columns   |   {keys}";
        _statusNote.Text = _noteText.Length > 0 ? _noteText
            : _editing && !_store.HasKey ? "No primary key: rows that have an identical twin cannot be changed."
            : _editing ? "Blank cells take the column's default value."
            : "Read only. Click Edit to change rows.";
    }
    #endregion

    #region Private Event Handlers
    private void HandleDisposed(object? sender, EventArgs e)
    {
        foreach (Image image in _images)
        {
            image.Dispose();
        }

        _images.Clear();
    }

    private void HandleRefreshClick(object? sender, EventArgs e) => Reload();

    private void HandleEditClick(object? sender, EventArgs e) => SetEditing(!_editing);

    private void HandleAddRowClick(object? sender, EventArgs e) => AddRow();

    private void HandleDeleteClick(object? sender, EventArgs e) => DeleteSelection();

    private void HandleSaveClick(object? sender, EventArgs e) => SaveRows();

    private void HandleRevertClick(object? sender, EventArgs e) => RevertCurrentRow();

    private void HandleNullClick(object? sender, EventArgs e) => SetSelectionToNull();

    private void HandleInfoBarClick(object? sender, EventArgs e) => GoToError();

    private void HandleGridStateChanged(object? sender, EventArgs e) => UpdateToolbar();

    private void HandleLimitClick(object? sender, EventArgs e)
    {
        if (sender is ToolStripItem { Tag: int limit })
        {
            Reload(limit);
        }
    }

    private void HandleCellValueNeeded(object? sender, DataGridViewCellValueEventArgs e)
    {
        if (e.RowIndex >= 0 && e.RowIndex < _rows.Count && e.ColumnIndex < _store.Columns.Count)
        {
            e.Value = _rows[e.RowIndex].Values[e.ColumnIndex];
        }
    }

    private void HandleCellValuePushed(object? sender, DataGridViewCellValueEventArgs e)
    {
        if (e.ColumnIndex >= _store.Columns.Count || e.RowIndex < 0)
        {
            return;
        }

        object? value = e.Value is DBNull ? null : e.Value;
        RowItem item;
        if (e.RowIndex >= _rows.Count)
        {
            item = new RowItem(new object?[_store.Columns.Count], null);
            _rows.Add(item);
            QueueRowCountSync();
        }
        else
        {
            item = _rows[e.RowIndex];
            if (CellValueText.AreEqual(item.Values[e.ColumnIndex], value))
            {
                return;
            }
        }

        item.Values[e.ColumnIndex] = value;
        item.IsDirty = true;
        UpdateState();
    }

    private void HandleCellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex < 0 || e.ColumnIndex >= _store.Columns.Count)
        {
            return;
        }

        TableDataColumn column = _store.Columns[e.ColumnIndex];
        RowItem? item = e.RowIndex < _rows.Count ? _rows[e.RowIndex] : null;
        DataGridViewCellStyle style = e.CellStyle!;
        style.BackColor = item switch
        {
            { Error: not null } => ErrorRowColor,
            { IsDirty: true, IsNew: true } => NewRowColor,
            { IsDirty: true } => ChangedRowColor,
            _ => _editing && !column.IsEditable ? ReadOnlyColumnColor : SystemColors.Window,
        };
        if (column.ClrType == typeof(bool))
        {
            return;
        }

        bool hint = false;
        if (item is null)
        {
            e.Value = column.Identity ? "(auto)" : column.HasDefault ? "(default)" : e.ColumnIndex == FirstEditableColumn() ? "Type here to add a row" : string.Empty;
            hint = true;
        }
        else if (e.Value is null or DBNull)
        {
            e.Value = item.IsNew && column.Identity ? "(auto)" : item.IsNew && column.HasDefault ? "(default)" : "NULL";
            hint = true;
        }
        else
        {
            e.Value = CellValueText.Format(e.Value);
        }

        if (hint)
        {
            style.ForeColor = SystemColors.GrayText;
            style.Font = DesignerTheme.HintFont;
        }

        e.FormattingApplied = true;
    }

    private void HandleCellParsing(object? sender, DataGridViewCellParsingEventArgs e)
    {
        if (e.ColumnIndex >= _store.Columns.Count || e.RowIndex < 0)
        {
            return;
        }

        TableDataColumn column = _store.Columns[e.ColumnIndex];
        if (column.ClrType == typeof(bool))
        {
            return;
        }

        string? text = e.Value as string;
        object? current = e.RowIndex < _rows.Count ? _rows[e.RowIndex].Values[e.ColumnIndex] : null;
        if (column.ClrType == typeof(string) && string.IsNullOrEmpty(text) && current is null)
        {
            e.Value = null;
            e.ParsingApplied = true;
        }
        else if (CellValueText.TryParse(column.ClrType, text, out object? value, out _))
        {
            e.Value = value;
            e.ParsingApplied = true;
        }
    }

    private void HandleCellValidating(object? sender, DataGridViewCellValidatingEventArgs e)
    {
        if (e.ColumnIndex >= _store.Columns.Count || e.RowIndex < 0 || !_grid.IsCurrentCellInEditMode || e.FormattedValue is not string text)
        {
            return;
        }

        TableDataColumn column = _store.Columns[e.ColumnIndex];
        string? error = null;
        if (!CellValueText.TryParse(column.ClrType, text, out _, out error) && error is null)
        {
            error = "The value is not valid.";
        }
        else if (column.ClrType == typeof(string) && column.MaxLength > 0 && text.Length > column.MaxLength)
        {
            error = $"The text is {text.Length:N0} characters long, and this column holds at most {column.MaxLength:N0}.";
        }

        if (error is not null)
        {
            _grid[e.ColumnIndex, e.RowIndex].ErrorText = error;
            SetNote(error + " Press Esc to put the old value back.");
            e.Cancel = true;
        }
    }

    private void HandleCellEndEdit(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex >= 0 && e.ColumnIndex >= 0)
        {
            _grid[e.ColumnIndex, e.RowIndex].ErrorText = string.Empty;
        }

        SetNote(string.Empty);
    }

    private void HandleRowValidated(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= _rows.Count)
        {
            return;
        }

        RowItem item = _rows[e.RowIndex];
        if (!item.IsDirty)
        {
            return;
        }

        if (item.IsNew && item.Values.All(v => v is null))
        {
            // A blank row is dropped once the grid has finished moving off it.
            BeginInvoke(() =>
            {
                if (!IsDisposed)
                {
                    CommitRow(item);
                }
            });
            return;
        }

        CommitRow(item);
    }

    private void HandleRowErrorTextNeeded(object? sender, DataGridViewRowErrorTextNeededEventArgs e)
    {
        if (e.RowIndex >= 0 && e.RowIndex < _rows.Count)
        {
            e.ErrorText = _rows[e.RowIndex].Error ?? string.Empty;
        }
    }

    private void HandleEditingControlShowing(object? sender, DataGridViewEditingControlShowingEventArgs e)
    {
        if (e.Control is not TextBox box || _grid.CurrentCell is not { } cell || cell.ColumnIndex >= _store.Columns.Count)
        {
            return;
        }

        TableDataColumn column = _store.Columns[cell.ColumnIndex];
        object? current = cell.RowIndex < _rows.Count ? _rows[cell.RowIndex].Values[cell.ColumnIndex] : null;
        box.MaxLength = column.ClrType == typeof(string) && column.MaxLength > 0 ? column.MaxLength : 0;
        if (current is null)
        {
            box.Text = string.Empty;
        }
    }

    private void HandleCurrentCellDirtyStateChanged(object? sender, EventArgs e)
    {
        if (_grid.IsCurrentCellDirty && _grid.CurrentCell is DataGridViewCheckBoxCell)
        {
            _grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
        }
    }

    private void HandleColumnHeaderClick(object? sender, DataGridViewCellMouseEventArgs e)
    {
        if (e.ColumnIndex < 0 || e.ColumnIndex >= _store.Columns.Count)
        {
            return;
        }

        if (!EndGridEdit())
        {
            return;
        }

        _sortAscending = _sortColumn != e.ColumnIndex || !_sortAscending;
        _sortColumn = e.ColumnIndex;
        ApplySort();
        _grid.Invalidate();
    }

    private void HandleDataError(object? sender, DataGridViewDataErrorEventArgs e)
    {
        e.ThrowException = false;
        SetNote(e.Exception?.Message ?? "The value could not be shown.");
    }
    #endregion

    #region Private Types
    private sealed class RowItem(object?[] values, object?[]? stored)
    {
        /// <summary>Gets or sets the values shown, including edits not yet saved.</summary>
        public object?[] Values { get; set; } = values;

        /// <summary>Gets or sets the row as the table stores it; null for a row that was never saved.</summary>
        public object?[]? Stored { get; set; } = stored;

        /// <summary>Gets or sets a value indicating whether the row has changes that are not saved.</summary>
        public bool IsDirty
        {
            get; set;
        }

        /// <summary>Gets or sets why the table refused the row's changes.</summary>
        public string? Error
        {
            get; set;
        }

        /// <summary>Gets a value indicating whether the row has not been added to the table yet.</summary>
        public bool IsNew => Stored is null;
    }
    #endregion
}
