namespace NetDb.Management.Studio.TableDesigner;

internal sealed partial class TableDesignerDialog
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

    #region Private Member Declarations
    private DataGridView _grid = null!;
    private string? _pendingName;
    private int _dragRow = -1;
    private Point _dragOrigin;
    private int _dropRow = -1;
    #endregion

    #region Private Methods / Functions
    private void BuildColumnsPage()
    {
        _grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            VirtualMode = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            AllowDrop = true,
            MultiSelect = true,
            SelectionMode = DataGridViewSelectionMode.RowHeaderSelect,
            EditMode = DataGridViewEditMode.EditOnKeystrokeOrF2,
            BackgroundColor = SystemColors.Window,
            BorderStyle = BorderStyle.None,
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
            ColumnHeadersHeight = 30,
            EnableHeadersVisualStyles = false,
            GridColor = SystemColors.ControlLight,
            RowHeadersWidth = 26,
            RowHeadersWidthSizeMode = DataGridViewRowHeadersWidthSizeMode.DisableResizing,
            Font = DesignerTheme.TextFont,
            ShowCellToolTips = true,
            StandardTab = false,
        };
        _grid.RowTemplate.Height = 28;
        _grid.ColumnHeadersDefaultCellStyle.BackColor = SystemColors.Control;
        _grid.ColumnHeadersDefaultCellStyle.ForeColor = SystemColors.ControlText;
        _grid.ColumnHeadersDefaultCellStyle.Font = DesignerTheme.BoldFont;
        _grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = SystemColors.Control;
        _grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(4, 0, 0, 0);
        _grid.RowHeadersDefaultCellStyle.BackColor = SystemColors.Control;
        _grid.RowHeadersDefaultCellStyle.SelectionBackColor = DesignerTheme.Accent;
        _grid.DefaultCellStyle.Padding = new Padding(4, 0, 0, 0);
        _grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(205, 225, 250);
        _grid.DefaultCellStyle.SelectionForeColor = SystemColors.ControlText;

        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Marker", HeaderText = string.Empty, Width = 40, ReadOnly = true, Resizable = DataGridViewTriState.False, SortMode = DataGridViewColumnSortMode.NotSortable, DefaultCellStyle = { Padding = new Padding(0) } });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "ColumnName", HeaderText = "Column Name", Width = 190, SortMode = DataGridViewColumnSortMode.NotSortable });
        var typeColumn = new DataGridViewComboBoxColumn
        {
            Name = "DataType",
            HeaderText = "Data Type",
            Width = 210,
            FlatStyle = FlatStyle.Flat,
            DisplayStyle = DataGridViewComboBoxDisplayStyle.Nothing,
            DropDownWidth = 260,
            SortMode = DataGridViewColumnSortMode.NotSortable,
        };
        _grid.Columns.Add(typeColumn);
        FillTypeItems();
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Length", HeaderText = "Length", Width = 80, SortMode = DataGridViewColumnSortMode.NotSortable });
        _grid.Columns.Add(new DataGridViewCheckBoxColumn { Name = "AllowNull", HeaderText = "Allow Null", Width = 84, SortMode = DataGridViewColumnSortMode.NotSortable });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "DefaultValue", HeaderText = "Default Value", Width = 150, SortMode = DataGridViewColumnSortMode.NotSortable });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Description", HeaderText = "Description", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, MinimumWidth = 120, SortMode = DataGridViewColumnSortMode.NotSortable });
        _grid.RowCount = 1;

        _grid.CellValueNeeded += HandleGridValueNeeded;
        _grid.CellValuePushed += HandleGridValuePushed;
        _grid.CellPainting += HandleGridCellPainting;
        _grid.CellFormatting += HandleGridCellFormatting;
        _grid.CellBeginEdit += HandleGridBeginEdit;
        _grid.CellToolTipTextNeeded += HandleGridToolTip;
        _grid.CurrentCellDirtyStateChanged += HandleGridDirtyStateChanged;
        _grid.CurrentCellChanged += HandleGridCurrentCellChanged;
        _grid.SelectionChanged += HandleGridSelectionChanged;
        _grid.DataError += (_, e) => e.ThrowException = false;
        _grid.KeyDown += HandleGridKeyDown;
        _grid.MouseDown += HandleGridMouseDown;
        _grid.MouseMove += HandleGridMouseMove;
        _grid.DragOver += HandleGridDragOver;
        _grid.DragDrop += HandleGridDragDrop;
        _grid.DragLeave += (_, _) => SetDropRow(-1);
        _grid.Paint += HandleGridPaint;
        _grid.EditingControlShowing += HandleGridEditingControlShowing;

        _columnsPage.Controls.Add(_grid);
        _columnsPage.Controls.Add(BuildPropertiesPanel());
    }

    private void FillTypeItems()
    {
        object[] items = TypeCatalog.All.Select(t => (object)t.DisplayNameFor(TypeCatalog.Naming)).ToArray();
        var column = (DataGridViewComboBoxColumn)_grid.Columns[TypeColumn];
        column.Items.Clear();
        column.Items.AddRange(items);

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

    #region Private Event Handlers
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
            LengthColumn => column.Type.HasLength ? (column.Length < 0 ? "MAX" : column.Length.ToString(System.Globalization.CultureInfo.InvariantCulture)) : string.Empty,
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

        string text = Convert.ToString(e.Value, System.Globalization.CultureInfo.CurrentCulture) ?? string.Empty;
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
                    : int.TryParse(text.Trim(), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int parsed) ? parsed : 0;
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
        data.SetData(DragFormat, row.ToString(System.Globalization.CultureInfo.InvariantCulture));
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
}
