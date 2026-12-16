namespace NetDb.Management.Studio.TableDesigner;

internal sealed partial class TableDesignerDialog
{
    #region Private Member Declarations
    private TextBox _pkNameBox = null!;
    private Label _pkColumnsLabel = null!;
    private ListBox _indexList = null!;
    private Button _indexAddButton = null!;
    private Button _indexRemoveButton = null!;
    private Panel _indexEditor = null!;
    private Label _indexEmpty = null!;
    private TextBox _indexNameBox = null!;
    private CheckBox _indexUniqueBox = null!;
    private CheckedListBox _indexColumns = null!;
    private Label _indexOrderLabel = null!;
    #endregion

    #region Private Methods / Functions
    private void BuildKeysPage()
    {
        var pkGroup = new TableLayoutPanel { Dock = DockStyle.Top, Height = 62, ColumnCount = 2, RowCount = 2 };
        pkGroup.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        pkGroup.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        pkGroup.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        pkGroup.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var pkLabel = new Label { Text = "Primary key name", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 0, 10, 0) };
        _pkNameBox = new TextBox { Width = 260, Anchor = AnchorStyles.Left, MaxLength = 128, AccessibleName = "Primary key name" };
        DesignerTheme.Style(_pkNameBox);
        _pkNameBox.TextChanged += (_, _) => Edit(() => _design.PrimaryKeyName = _pkNameBox.Text.Length == 0 ? null : _pkNameBox.Text, "pk-name");
        _pkColumnsLabel = new Label { AutoSize = true, ForeColor = SystemColors.GrayText, Anchor = AnchorStyles.Left, Margin = new Padding(0, 4, 0, 0) };
        pkGroup.Controls.Add(pkLabel, 0, 0);
        pkGroup.Controls.Add(_pkNameBox, 1, 0);
        pkGroup.Controls.Add(_pkColumnsLabel, 0, 1);
        pkGroup.SetColumnSpan(_pkColumnsLabel, 2);

        var heading = new Label { Dock = DockStyle.Top, Height = 30, Text = "Indexes and unique keys", Font = DesignerTheme.BoldFont, TextAlign = ContentAlignment.BottomLeft };

        _indexList = new ListBox { Dock = DockStyle.Fill, IntegralHeight = false, Font = DesignerTheme.TextFont, BorderStyle = BorderStyle.FixedSingle, AccessibleName = "Indexes" };
        _indexList.SelectedIndexChanged += (_, _) =>
        {
            if (!_loading)
            {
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
        };
        _indexAddButton = new Button { Text = "Add Index", AutoSize = true, Anchor = AnchorStyles.Left };
        _indexRemoveButton = new Button { Text = "Remove", AutoSize = true, Anchor = AnchorStyles.Left };
        _indexAddButton.Click += (_, _) => AddIndex();
        _indexRemoveButton.Click += (_, _) => RemoveIndex();
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 38, Padding = new Padding(0, 6, 0, 0) };
        buttons.Controls.Add(_indexAddButton);
        buttons.Controls.Add(_indexRemoveButton);
        var left = new Panel { Dock = DockStyle.Left, Width = 260, Padding = new Padding(0, 0, 12, 0) };
        left.Controls.Add(_indexList);
        left.Controls.Add(buttons);

        _indexEditor = new Panel { Dock = DockStyle.Fill };
        _indexEmpty = new Label { Dock = DockStyle.Top, Height = 40, ForeColor = SystemColors.GrayText, Text = "This table has no indexes. Click Add Index to make one.", TextAlign = ContentAlignment.MiddleLeft, Visible = false };
        _indexNameBox = new TextBox { Dock = DockStyle.Top, MaxLength = 128, AccessibleName = "Index name" };
        _indexUniqueBox = new CheckBox { Dock = DockStyle.Top, Height = 30, Text = "Unique - no two rows may have the same values", AccessibleName = "Unique" };
        var columnsLabel = new Label { Dock = DockStyle.Top, Height = 26, Text = "Columns - check them in the order the index should use them", ForeColor = SystemColors.GrayText, TextAlign = ContentAlignment.BottomLeft };
        _indexColumns = new CheckedListBox { Dock = DockStyle.Fill, CheckOnClick = true, IntegralHeight = false, BorderStyle = BorderStyle.FixedSingle, Font = DesignerTheme.TextFont, AccessibleName = "Index columns" };
        _indexOrderLabel = new Label { Dock = DockStyle.Bottom, Height = 28, ForeColor = SystemColors.GrayText, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
        var nameLabel = new Label { Dock = DockStyle.Top, Height = 24, Text = "Name", ForeColor = SystemColors.GrayText, TextAlign = ContentAlignment.BottomLeft };
        DesignerTheme.Style(_indexNameBox);
        _indexNameBox.TextChanged += (_, _) => EditIndex(i => i.Name = _indexNameBox.Text, "index-name");
        _indexUniqueBox.CheckedChanged += (_, _) => EditIndex(i => i.IsUnique = _indexUniqueBox.Checked, null);
        _indexColumns.ItemCheck += HandleIndexColumnCheck;
        _indexEditor.Controls.Add(_indexColumns);
        _indexEditor.Controls.Add(_indexOrderLabel);
        _indexEditor.Controls.Add(columnsLabel);
        _indexEditor.Controls.Add(_indexUniqueBox);
        _indexEditor.Controls.Add(_indexNameBox);
        _indexEditor.Controls.Add(nameLabel);
        _indexEditor.Controls.Add(_indexEmpty);

        _keysPage.Controls.Add(_indexEditor);
        _keysPage.Controls.Add(left);
        _keysPage.Controls.Add(heading);
        _keysPage.Controls.Add(pkGroup);
    }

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

        Edit(() => change(index), property is null ? null : property + ":" + _indexList.SelectedIndex.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }
    #endregion

    #region Private Event Handlers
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
}
