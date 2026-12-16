using System.Data;

namespace NetDb.Management.Studio.TableDesigner;

internal sealed partial class TableDesignerDialog
{
    #region Private Types
    private sealed record RuleChoice(string Text, Rule Rule)
    {
        public override string ToString() => Text;
    }
    #endregion

    #region Private Member Declarations
    private static readonly RuleChoice[] RuleChoices =
    [
        new("No action", Rule.None),
        new("Cascade - follow the parent", Rule.Cascade),
        new("Set to null", Rule.SetNull),
        new("Set to the default value", Rule.SetDefault),
    ];

    private ListBox _relationList = null!;
    private Button _relationAddButton = null!;
    private Button _relationRemoveButton = null!;
    private Panel _relationEditor = null!;
    private Label _relationEmpty = null!;
    private TextBox _relationNameBox = null!;
    private ComboBox _parentBox = null!;
    private ComboBox _deleteRuleBox = null!;
    private ComboBox _updateRuleBox = null!;
    private DataGridView _mapGrid = null!;
    private Button _pairAddButton = null!;
    private Button _pairRemoveButton = null!;
    private DataGridViewComboBoxColumn _mapOwnColumn = null!;
    private DataGridViewComboBoxColumn _mapParentColumn = null!;
    #endregion

    #region Private Methods / Functions
    private void BuildRelationsPage()
    {
        _relationList = new ListBox { Dock = DockStyle.Fill, IntegralHeight = false, Font = DesignerTheme.TextFont, BorderStyle = BorderStyle.FixedSingle, AccessibleName = "Relationships" };
        _relationList.SelectedIndexChanged += (_, _) =>
        {
            if (!_loading)
            {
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
        };
        _relationAddButton = new Button { Text = "Add Relationship", AutoSize = true };
        _relationRemoveButton = new Button { Text = "Remove", AutoSize = true };
        _relationAddButton.Click += (_, _) => AddRelationship();
        _relationRemoveButton.Click += (_, _) => RemoveRelationship();
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 38, Padding = new Padding(0, 6, 0, 0) };
        buttons.Controls.Add(_relationAddButton);
        buttons.Controls.Add(_relationRemoveButton);
        var left = new Panel { Dock = DockStyle.Left, Width = 260, Padding = new Padding(0, 0, 12, 0) };
        left.Controls.Add(_relationList);
        left.Controls.Add(buttons);

        _relationEditor = new Panel { Dock = DockStyle.Fill };
        _relationEmpty = new Label { Dock = DockStyle.Top, Height = 40, ForeColor = SystemColors.GrayText, TextAlign = ContentAlignment.MiddleLeft, Visible = false, Text = "This table has no relationships. Click Add Relationship to link it to another table." };
        _relationNameBox = new TextBox { Dock = DockStyle.Fill, MaxLength = 128, AccessibleName = "Relationship name" };
        _parentBox = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, AccessibleName = "Parent table" };
        _deleteRuleBox = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, AccessibleName = "When a parent row is deleted" };
        _updateRuleBox = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, AccessibleName = "When a parent key changes" };
        _deleteRuleBox.Items.AddRange(RuleChoices.Cast<object>().ToArray());
        _updateRuleBox.Items.AddRange(RuleChoices.Cast<object>().ToArray());
        foreach (Control control in new Control[] { _relationNameBox, _parentBox, _deleteRuleBox, _updateRuleBox })
        {
            DesignerTheme.Style(control);
        }

        _relationNameBox.TextChanged += (_, _) => EditRelationship(k => k.Name = _relationNameBox.Text, "relation-name");
        _parentBox.SelectedIndexChanged += (_, _) => ChangeParentTable();
        _deleteRuleBox.SelectedIndexChanged += (_, _) => EditRelationship(k => k.DeleteRule = ((RuleChoice)_deleteRuleBox.SelectedItem!).Rule, null);
        _updateRuleBox.SelectedIndexChanged += (_, _) => EditRelationship(k => k.UpdateRule = ((RuleChoice)_updateRuleBox.SelectedItem!).Rule, null);

        var form = new TableLayoutPanel { Dock = DockStyle.Top, Height = 132, ColumnCount = 2, RowCount = 4 };
        form.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170));
        form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < 4; i++)
        {
            form.RowStyles.Add(new RowStyle(SizeType.Absolute, 33));
        }

        AddFormRow(form, 0, "Name", _relationNameBox);
        AddFormRow(form, 1, "Parent table", _parentBox);
        AddFormRow(form, 2, "When a parent row is deleted", _deleteRuleBox);
        AddFormRow(form, 3, "When a parent key changes", _updateRuleBox);

        var mapHeading = new Label { Dock = DockStyle.Top, Height = 32, Text = "Columns that match", Font = DesignerTheme.BoldFont, TextAlign = ContentAlignment.BottomLeft };
        _mapOwnColumn = new DataGridViewComboBoxColumn { HeaderText = "This table's column", Name = "Own", FlatStyle = FlatStyle.Flat, DisplayStyle = DataGridViewComboBoxDisplayStyle.Nothing, AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill };
        _mapParentColumn = new DataGridViewComboBoxColumn { HeaderText = "Parent column", Name = "Parent", FlatStyle = FlatStyle.Flat, DisplayStyle = DataGridViewComboBoxDisplayStyle.Nothing, AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill };
        _mapGrid = new DataGridView
        {
            Dock = DockStyle.Fill,
            VirtualMode = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            RowHeadersVisible = false,
            MultiSelect = false,
            BackgroundColor = SystemColors.Window,
            BorderStyle = BorderStyle.FixedSingle,
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
            ColumnHeadersHeight = 28,
            EnableHeadersVisualStyles = false,
            GridColor = SystemColors.ControlLight,
            Font = DesignerTheme.TextFont,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AccessibleName = "Matching columns",
        };
        _mapGrid.RowTemplate.Height = 28;
        _mapGrid.ColumnHeadersDefaultCellStyle.BackColor = SystemColors.Control;
        _mapGrid.ColumnHeadersDefaultCellStyle.ForeColor = SystemColors.ControlText;
        _mapGrid.ColumnHeadersDefaultCellStyle.SelectionBackColor = SystemColors.Control;
        _mapGrid.ColumnHeadersDefaultCellStyle.Font = DesignerTheme.BoldFont;
        _mapGrid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(205, 225, 250);
        _mapGrid.DefaultCellStyle.SelectionForeColor = SystemColors.ControlText;
        _mapGrid.Columns.Add(_mapOwnColumn);
        _mapGrid.Columns.Add(_mapParentColumn);
        _mapGrid.CellValueNeeded += HandleMapValueNeeded;
        _mapGrid.CellValuePushed += HandleMapValuePushed;
        _mapGrid.CurrentCellDirtyStateChanged += (_, _) =>
        {
            if (_mapGrid.IsCurrentCellDirty)
            {
                _mapGrid.CommitEdit(DataGridViewDataErrorContexts.Commit);
            }
        };
        _mapGrid.DataError += (_, e) => e.ThrowException = false;
        _mapGrid.EditingControlShowing += (_, e) =>
        {
            if (e.Control is ComboBox combo)
            {
                combo.DropDownStyle = ComboBoxStyle.DropDownList;
            }
        };

        _pairAddButton = new Button { Text = "Add Pair", AutoSize = true };
        _pairRemoveButton = new Button { Text = "Remove Pair", AutoSize = true };
        _pairAddButton.Click += (_, _) => AddPair();
        _pairRemoveButton.Click += (_, _) => RemovePair();
        var pairButtons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 38, Padding = new Padding(0, 6, 0, 0) };
        pairButtons.Controls.Add(_pairAddButton);
        pairButtons.Controls.Add(_pairRemoveButton);

        _relationEditor.Controls.Add(_mapGrid);
        _relationEditor.Controls.Add(pairButtons);
        _relationEditor.Controls.Add(mapHeading);
        _relationEditor.Controls.Add(form);
        _relationEditor.Controls.Add(_relationEmpty);

        _relationsPage.Controls.Add(_relationEditor);
        _relationsPage.Controls.Add(left);
    }

    private static void AddFormRow(TableLayoutPanel form, int row, string text, Control control)
    {
        form.Controls.Add(new Label { Text = text, AutoSize = true, Anchor = AnchorStyles.Left, ForeColor = SystemColors.GrayText }, 0, row);
        control.Margin = new Padding(3, 3, 3, 3);
        form.Controls.Add(control, 1, row);
    }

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

        Edit(() => change(key), property is null ? null : property + ":" + _relationList.SelectedIndex.ToString(System.Globalization.CultureInfo.InvariantCulture));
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

    #region Private Event Handlers
    private void HandleMapValueNeeded(object? sender, DataGridViewCellValueEventArgs e)
    {
        ForeignKeyDesign? key = CurrentRelationship();
        List<string>? list = key is null ? null : e.ColumnIndex == 0 ? key.Columns : key.ParentColumns;
        e.Value = list is not null && e.RowIndex >= 0 && e.RowIndex < list.Count ? list[e.RowIndex] : string.Empty;
    }

    private void HandleMapValuePushed(object? sender, DataGridViewCellValueEventArgs e)
    {
        string text = Convert.ToString(e.Value, System.Globalization.CultureInfo.CurrentCulture) ?? string.Empty;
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
