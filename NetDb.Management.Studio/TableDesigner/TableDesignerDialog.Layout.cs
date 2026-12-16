using NetDb.Management.Studio.Controls;

namespace NetDb.Management.Studio.TableDesigner;

internal sealed partial class TableDesignerDialog
{
    #region Private Member Declarations
    private System.ComponentModel.IContainer? _components;
    private readonly List<Image> _images = [];
    private ToolTip _tips = null!;
    private ToolStrip _toolbar = null!;
    private ToolStripButton _saveButton = null!;
    private ToolStripButton _revertButton = null!;
    private ToolStripButton _undoButton = null!;
    private ToolStripButton _redoButton = null!;
    private ToolStripButton _keyButton = null!;
    private ToolStripButton _addButton = null!;
    private ToolStripButton _deleteButton = null!;
    private ToolStripButton _upButton = null!;
    private ToolStripButton _downButton = null!;
    private ToolStripButton _copyButton = null!;
    private ToolStripDropDownButton _namingButton = null!;
    private ToolStripMenuItem _sqlNamesItem = null!;
    private ToolStripMenuItem _dotNetNamesItem = null!;
    private Label _bannerState = null!;
    private TextBox _nameBox = null!;
    private TextBox _descriptionBox = null!;
    private Label _infoBar = null!;
    private TabControl _tabs = null!;
    private TabPage _columnsPage = null!;
    private TabPage _keysPage = null!;
    private TabPage _relationsPage = null!;
    private TabPage _previewPage = null!;
    private StatusStrip _status = null!;
    private ToolStripStatusLabel _statusSummary = null!;
    private ToolStripStatusLabel _statusNote = null!;
    private SqlSyntaxEditor _preview = null!;
    private string _noteText = string.Empty;
    #endregion

    #region Private Methods / Functions
    private void BuildLayout()
    {
        _components = new System.ComponentModel.Container();
        _tips = new ToolTip(_components) { ShowAlways = true };
        SuspendLayout();
        Font = DesignerTheme.TextFont;
        BackColor = SystemColors.Control;
        ClientSize = new Size(980, 680);
        MinimumSize = new Size(760, 520);
        AutoScaleMode = AutoScaleMode.Font;

        _tabs = new TabControl { Dock = DockStyle.Fill, Font = DesignerTheme.TextFont, Padding = new Point(14, 4), VisualStylesMode = VisualStylesMode.Latest };
        _columnsPage = new TabPage("Columns") { BackColor = SystemColors.Window, Padding = new Padding(0) };
        _keysPage = new TabPage("Indexes && Keys") { BackColor = SystemColors.Control, Padding = new Padding(10) };
        _relationsPage = new TabPage("Relationships") { BackColor = SystemColors.Control, Padding = new Padding(10) };
        _previewPage = new TabPage("SQL Preview") { BackColor = SystemColors.Window, Padding = new Padding(0) };
        _tabs.TabPages.AddRange([_columnsPage, _keysPage, _relationsPage, _previewPage]);
        _tabs.SelectedIndexChanged += HandleTabChanged;

        BuildColumnsPage();
        BuildKeysPage();
        BuildRelationsPage();
        BuildPreviewPage();

        _infoBar = new Label
        {
            Dock = DockStyle.Top,
            Height = 28,
            Visible = false,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(12, 0, 0, 0),
            BackColor = Color.FromArgb(253, 236, 236),
            ForeColor = DesignerTheme.Problem,
            Cursor = Cursors.Hand,
            AutoEllipsis = true,
        };
        _infoBar.Click += HandleInfoBarClick;
        _tips.SetToolTip(_infoBar, "Click to go to the problem.");

        Controls.Add(_tabs);
        Controls.Add(_infoBar);
        Controls.Add(BuildHeader());
        Controls.Add(BuildToolbar());
        Controls.Add(BuildBanner());
        Controls.Add(BuildStatus());
        ResumeLayout(false);
        PerformLayout();
    }

    private Panel BuildBanner()
    {
        var banner = new Panel { Dock = DockStyle.Top, Height = 30, BackColor = DesignerTheme.Accent };
        var title = new Label
        {
            Dock = DockStyle.Fill,
            Text = "Table Designer",
            Font = DesignerTheme.BoldFont,
            ForeColor = DesignerTheme.AccentText,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(12, 0, 0, 0),
        };
        _bannerState = new Label
        {
            Dock = DockStyle.Right,
            AutoSize = false,
            Width = 220,
            ForeColor = DesignerTheme.AccentText,
            TextAlign = ContentAlignment.MiddleRight,
            Padding = new Padding(0, 0, 12, 0),
        };
        banner.Controls.Add(title);
        banner.Controls.Add(_bannerState);
        return banner;
    }

    private ToolStrip BuildToolbar()
    {
        _toolbar = new ToolStrip
        {
            Dock = DockStyle.Top,
            GripStyle = ToolStripGripStyle.Hidden,
            RenderMode = ToolStripRenderMode.System,
            ImageScalingSize = new Size(16, 16),
            Padding = new Padding(8, 3, 8, 3),
            Font = DesignerTheme.TextFont,
            VisualStylesMode = VisualStylesMode.Latest,
        };
        Color ink = SystemColors.ControlText;
        _saveButton = AddButton("Save", Glyph("\uE74E", DesignerTheme.Accent), "Save the table (Ctrl+S).", (_, _) => Save(), true);
        _revertButton = AddButton("Revert", Glyph("\uE777", ink), "Discard the changes made since the last save.", (_, _) => Revert(), true);
        _toolbar.Items.Add(new ToolStripSeparator());
        _undoButton = AddButton("Undo", Glyph("\uE7A7", ink), "Undo (Ctrl+Z).", (_, _) => Undo(), false);
        _redoButton = AddButton("Redo", Glyph("\uE7A6", ink), "Redo (Ctrl+Y).", (_, _) => Redo(), false);
        _toolbar.Items.Add(new ToolStripSeparator());
        _keyButton = AddButton("Primary Key", KeyGlyph(), "Make the selected columns the primary key, or remove it.", (_, _) => TogglePrimaryKey(), true);
        _addButton = AddButton("Add Column", Glyph("\uE710", ink), "Add a column.", (_, _) => AddColumnAtSelection(), true);
        _deleteButton = AddButton("Delete", Glyph("\uE74D", DesignerTheme.Problem), "Delete the selected columns (Delete).", (_, _) => DeleteSelectedColumns(), true);
        _toolbar.Items.Add(new ToolStripSeparator());
        _upButton = AddButton("Move Up", Glyph("\uE74A", ink), "Move the column up (Alt+Up).", (_, _) => MoveSelectedColumn(-1), false);
        _downButton = AddButton("Move Down", Glyph("\uE74B", ink), "Move the column down (Alt+Down).", (_, _) => MoveSelectedColumn(1), false);
        _toolbar.Items.Add(new ToolStripSeparator());
        _copyButton = AddButton("Copy Script", Glyph("\uE8C8", ink), "Copy the SQL that saving will run.", (_, _) => CopyScript(), true);
        AddNamingMenu();
        return _toolbar;
    }

    private void AddNamingMenu()
    {
        _sqlNamesItem = new ToolStripMenuItem("SQL type names  (VARCHAR, INT, BIT ...)", null, (_, _) => TypeCatalog.Naming = TypeNaming.Sql);
        _dotNetNamesItem = new ToolStripMenuItem(".NET type names  (String, Int32, Boolean ...)", null, (_, _) => TypeCatalog.Naming = TypeNaming.DotNet);
        _namingButton = new ToolStripDropDownButton(string.Empty, Glyph("\uE8D2", SystemColors.ControlText), null, "TypeNames")
        {
            Alignment = ToolStripItemAlignment.Right,
            DisplayStyle = ToolStripItemDisplayStyle.ImageAndText,
            ToolTipText = "Choose whether data types are shown with SQL names or .NET names.",
            AccessibleName = "Type names",
            Padding = new Padding(4, 2, 4, 2),
        };
        _namingButton.DropDownItems.AddRange([_sqlNamesItem, _dotNetNamesItem]);
        _toolbar.Items.Add(_namingButton);
        UpdateNamingMenu();
    }

    private void UpdateNamingMenu()
    {
        bool sql = TypeCatalog.Naming == TypeNaming.Sql;
        _sqlNamesItem.Checked = sql;
        _dotNetNamesItem.Checked = !sql;
        _namingButton.Text = sql ? "Types: SQL" : "Types: .NET";
    }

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

    private ToolStripButton AddButton(string text, Image image, string tip, EventHandler click, bool showText)
    {
        var button = new ToolStripButton(text, image, click)
        {
            ToolTipText = tip,
            DisplayStyle = showText ? ToolStripItemDisplayStyle.ImageAndText : ToolStripItemDisplayStyle.Image,
            Padding = new Padding(4, 2, 4, 2),
            AccessibleName = text,
        };
        _toolbar.Items.Add(button);
        return button;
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

    private Panel BuildHeader()
    {
        var header = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 46,
            Padding = new Padding(12, 8, 12, 6),
            ColumnCount = 4,
            RowCount = 1,
            BackColor = SystemColors.Control,
        };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 240));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _nameBox = new TextBox { Dock = DockStyle.Fill, MaxLength = 128, AccessibleName = "Table name", PlaceholderText = "Table name" };
        _descriptionBox = new TextBox { Dock = DockStyle.Fill, AccessibleName = "Table description", PlaceholderText = "What is this table for?" };
        DesignerTheme.Style(_nameBox);
        DesignerTheme.Style(_descriptionBox);
        _nameBox.TextChanged += HandleTableNameChanged;
        _descriptionBox.TextChanged += HandleTableDescriptionChanged;
        header.Controls.Add(FieldLabel("Table name", 0, 0, 8), 0, 0);
        header.Controls.Add(_nameBox, 1, 0);
        header.Controls.Add(FieldLabel("Description", 12, 0, 8), 2, 0);
        header.Controls.Add(_descriptionBox, 3, 0);
        return header;
    }

    private static Label FieldLabel(string text, int left, int top, int right) => new()
    {
        Text = text,
        AutoSize = true,
        Anchor = AnchorStyles.Left,
        Margin = new Padding(left, top, right, 0),
        ForeColor = SystemColors.GrayText,
    };

    private StatusStrip BuildStatus()
    {
        _status = new StatusStrip { Dock = DockStyle.Bottom, SizingGrip = false, BackColor = SystemColors.Control, Font = DesignerTheme.TextFont };
        _statusSummary = new ToolStripStatusLabel { Text = string.Empty };
        _statusNote = new ToolStripStatusLabel { Spring = true, TextAlign = ContentAlignment.MiddleRight, ForeColor = SystemColors.GrayText };
        _status.Items.AddRange([_statusSummary, _statusNote]);
        return _status;
    }

    private void BuildPreviewPage()
    {
        _preview = new SqlSyntaxEditor
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            BorderStyle = BorderStyle.None,
            Font = new Font("Consolas", 11F),
            WordWrap = false,
            HideSelection = false,
        };
        var hint = new Label
        {
            Dock = DockStyle.Top,
            Height = 26,
            Text = "This is the exact script that runs when you save.",
            ForeColor = SystemColors.GrayText,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(10, 0, 0, 0),
            BackColor = SystemColors.Control,
        };
        _previewPage.Controls.Add(_preview);
        _previewPage.Controls.Add(hint);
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
    #endregion

    #region Private Event Handlers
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
}
