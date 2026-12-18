#nullable disable
using NetDb.Management.Studio.Controls;

namespace NetDb.Management.Studio.TableDesigner;

partial class TableDesignerDialog
{
    /// <summary>
    /// Required designer variable.
    /// </summary>
    private System.ComponentModel.IContainer components = null;

    /// <summary>
    /// Clean up any resources being used.
    /// </summary>
    /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }

        base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    /// <summary>
    /// Required method for Designer support - do not modify
    /// the contents of this method with the code editor.
    /// </summary>
    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        DataGridViewCellStyle dataGridViewCellStyle1 = new DataGridViewCellStyle();
        DataGridViewCellStyle dataGridViewCellStyle2 = new DataGridViewCellStyle();
        DataGridViewCellStyle dataGridViewCellStyle3 = new DataGridViewCellStyle();
        DataGridViewCellStyle dataGridViewCellStyle4 = new DataGridViewCellStyle();
        System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(TableDesignerDialog));
        _tips = new ToolTip(components);
        _infoBar = new Label();
        _tabs = new TabControl();
        _columnsPage = new TabPage();
        _grid = new EditGridView();
        _colMarker = new DataGridViewTextBoxColumn();
        _colName = new DataGridViewTextBoxColumn();
        _colType = new DataGridViewComboBoxColumn();
        _colLength = new DataGridViewTextBoxColumn();
        _colNull = new DataGridViewCheckBoxColumn();
        _colDefault = new DataGridViewTextBoxColumn();
        _colDescription = new DataGridViewTextBoxColumn();
        _propsPanel = new Panel();
        _propsLayout = new TableLayoutPanel();
        _propTitle = new Label();
        _propHint = new Label();
        _lengthLabel = new Label();
        _lengthRow = new FlowLayoutPanel();
        _lengthBox = new NumericUpDown();
        _maxBox = new CheckBox();
        _identityBox = new CheckBox();
        _seedLabel = new Label();
        _seedBox = new NumericUpDown();
        _stepLabel = new Label();
        _stepBox = new NumericUpDown();
        _defaultLabel = new Label();
        _defaultBox = new TextBox();
        _notesLabel = new Label();
        _notesBox = new TextBox();
        _propsDivider = new Panel();
        _keysPage = new TabPage();
        _indexEditor = new Panel();
        _indexColumns = new CheckedListBox();
        _indexOrderLabel = new Label();
        _indexColumnsLabel = new Label();
        _indexUniqueBox = new CheckBox();
        _indexNameBox = new TextBox();
        _indexNameLabel = new Label();
        _indexEmpty = new Label();
        _indexLeft = new Panel();
        _indexList = new ListBox();
        _indexButtons = new FlowLayoutPanel();
        _indexAddButton = new Button();
        _indexRemoveButton = new Button();
        _indexHeading = new Label();
        _pkGroup = new TableLayoutPanel();
        _pkLabel = new Label();
        _pkNameBox = new TextBox();
        _pkColumnsLabel = new Label();
        _relationsPage = new TabPage();
        _relationEditor = new Panel();
        _mapGrid = new EditGridView();
        _mapOwnColumn = new DataGridViewComboBoxColumn();
        _mapParentColumn = new DataGridViewComboBoxColumn();
        _pairButtons = new FlowLayoutPanel();
        _pairAddButton = new Button();
        _pairRemoveButton = new Button();
        _mapHeading = new Label();
        _relationForm = new TableLayoutPanel();
        _relationNameLabel = new Label();
        _relationNameBox = new TextBox();
        _parentLabel = new Label();
        _parentBox = new ComboBox();
        _deleteRuleLabel = new Label();
        _deleteRuleBox = new ComboBox();
        _updateRuleLabel = new Label();
        _updateRuleBox = new ComboBox();
        _relationEmpty = new Label();
        _relationLeft = new Panel();
        _relationList = new ListBox();
        _relationButtons = new FlowLayoutPanel();
        _relationAddButton = new Button();
        _relationRemoveButton = new Button();
        _previewPage = new TabPage();
        _preview = new SqlSyntaxEditor();
        _previewHint = new Label();
        _header = new TableLayoutPanel();
        _nameLabel = new Label();
        _nameBox = new TextBox();
        _descriptionLabel = new Label();
        _descriptionBox = new TextBox();
        _toolbar = new ToolStrip();
        _saveButton = new ToolStripButton();
        _revertButton = new ToolStripButton();
        _separator1 = new ToolStripSeparator();
        _undoButton = new ToolStripButton();
        _redoButton = new ToolStripButton();
        _separator2 = new ToolStripSeparator();
        _keyButton = new ToolStripButton();
        _addButton = new ToolStripButton();
        _deleteButton = new ToolStripButton();
        _separator3 = new ToolStripSeparator();
        _upButton = new ToolStripButton();
        _downButton = new ToolStripButton();
        _separator4 = new ToolStripSeparator();
        _copyButton = new ToolStripButton();
        _namingButton = new ToolStripDropDownButton();
        _sqlNamesItem = new ToolStripMenuItem();
        _dotNetNamesItem = new ToolStripMenuItem();
        _banner = new Panel();
        _bannerTitle = new Label();
        _bannerState = new Label();
        _status = new StatusStrip();
        _statusSummary = new ToolStripStatusLabel();
        _statusNote = new ToolStripStatusLabel();
        _tabs.SuspendLayout();
        _columnsPage.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)_grid).BeginInit();
        _propsPanel.SuspendLayout();
        _propsLayout.SuspendLayout();
        _lengthRow.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)_lengthBox).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_seedBox).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_stepBox).BeginInit();
        _keysPage.SuspendLayout();
        _indexEditor.SuspendLayout();
        _indexLeft.SuspendLayout();
        _indexButtons.SuspendLayout();
        _pkGroup.SuspendLayout();
        _relationsPage.SuspendLayout();
        _relationEditor.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)_mapGrid).BeginInit();
        _pairButtons.SuspendLayout();
        _relationForm.SuspendLayout();
        _relationLeft.SuspendLayout();
        _relationButtons.SuspendLayout();
        _previewPage.SuspendLayout();
        _header.SuspendLayout();
        _toolbar.SuspendLayout();
        _banner.SuspendLayout();
        _status.SuspendLayout();
        SuspendLayout();
        // 
        // _infoBar
        // 
        _infoBar.AutoEllipsis = true;
        _infoBar.BackColor = Color.FromArgb(253, 236, 236);
        _infoBar.Cursor = Cursors.Hand;
        _infoBar.Dock = DockStyle.Top;
        _infoBar.ForeColor = Color.FromArgb(200, 40, 40);
        _infoBar.Location = new Point(0, 108);
        _infoBar.Name = "_infoBar";
        _infoBar.Padding = new Padding(12, 0, 0, 0);
        _infoBar.Size = new Size(980, 28);
        _infoBar.TabIndex = 1;
        _infoBar.TextAlign = ContentAlignment.MiddleLeft;
        _tips.SetToolTip(_infoBar, "Click to go to the problem.");
        _infoBar.Visible = false;
        _infoBar.Click += HandleInfoBarClick;
        // 
        // _tabs
        // 
        _tabs.Controls.Add(_columnsPage);
        _tabs.Controls.Add(_keysPage);
        _tabs.Controls.Add(_relationsPage);
        _tabs.Controls.Add(_previewPage);
        _tabs.Dock = DockStyle.Fill;
        _tabs.Location = new Point(0, 136);
        _tabs.Name = "_tabs";
        _tabs.Padding = new Point(14, 4);
        _tabs.SelectedIndex = 0;
        _tabs.Size = new Size(980, 522);
        _tabs.TabIndex = 0;
        _tabs.VisualStylesMode = VisualStylesMode.Latest;
        _tabs.SelectedIndexChanged += HandleTabChanged;
        // 
        // _columnsPage
        // 
        _columnsPage.BackColor = SystemColors.Window;
        _columnsPage.Controls.Add(_grid);
        _columnsPage.Controls.Add(_propsPanel);
        _columnsPage.Location = new Point(4, 28);
        _columnsPage.Name = "_columnsPage";
        _columnsPage.Size = new Size(972, 490);
        _columnsPage.TabIndex = 0;
        _columnsPage.Text = "Columns";
        // 
        // _grid
        // 
        _grid.AllowDrop = true;
        _grid.AllowUserToDeleteRows = false;
        _grid.AllowUserToResizeRows = false;
        _grid.BackgroundColor = SystemColors.Window;
        _grid.BorderStyle = BorderStyle.None;
        _grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        _grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
        dataGridViewCellStyle1.Alignment = DataGridViewContentAlignment.MiddleLeft;
        dataGridViewCellStyle1.BackColor = SystemColors.Control;
        dataGridViewCellStyle1.Font = new Font("Segoe UI", 9.75F, FontStyle.Bold);
        dataGridViewCellStyle1.ForeColor = SystemColors.ControlText;
        dataGridViewCellStyle1.Padding = new Padding(4, 0, 0, 0);
        dataGridViewCellStyle1.SelectionBackColor = SystemColors.Control;
        dataGridViewCellStyle1.SelectionForeColor = SystemColors.HighlightText;
        dataGridViewCellStyle1.WrapMode = DataGridViewTriState.True;
        _grid.ColumnHeadersDefaultCellStyle = dataGridViewCellStyle1;
        _grid.ColumnHeadersHeight = 30;
        _grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        _grid.Columns.AddRange(new DataGridViewColumn[] { _colMarker, _colName, _colType, _colLength, _colNull, _colDefault, _colDescription });
        dataGridViewCellStyle2.Alignment = DataGridViewContentAlignment.MiddleLeft;
        dataGridViewCellStyle2.BackColor = SystemColors.Window;
        dataGridViewCellStyle2.Font = new Font("Segoe UI", 9.75F);
        dataGridViewCellStyle2.ForeColor = SystemColors.ControlText;
        dataGridViewCellStyle2.Padding = new Padding(4, 0, 0, 0);
        dataGridViewCellStyle2.SelectionBackColor = Color.FromArgb(205, 225, 250);
        dataGridViewCellStyle2.SelectionForeColor = SystemColors.ControlText;
        dataGridViewCellStyle2.WrapMode = DataGridViewTriState.False;
        _grid.DefaultCellStyle = dataGridViewCellStyle2;
        _grid.Dock = DockStyle.Fill;
        _grid.EnableHeadersVisualStyles = false;
        _grid.GridColor = SystemColors.ActiveCaption;
        _grid.Location = new Point(0, 0);
        _grid.Name = "_grid";
        _grid.RowHeadersWidth = 26;
        _grid.RowHeadersWidthSizeMode = DataGridViewRowHeadersWidthSizeMode.DisableResizing;
        _grid.RowTemplate.Height = 28;
        _grid.Size = new Size(662, 490);
        _grid.StandardTab = true;
        _grid.TabIndex = 0;
        _grid.VirtualMode = true;
        _grid.VisualStylesMode = VisualStylesMode.Latest;
        _grid.CellBeginEdit += HandleGridBeginEdit;
        _grid.CellFormatting += HandleGridCellFormatting;
        _grid.CellPainting += HandleGridCellPainting;
        _grid.CellToolTipTextNeeded += HandleGridToolTip;
        _grid.CellValueNeeded += HandleGridValueNeeded;
        _grid.CellValuePushed += HandleGridValuePushed;
        _grid.CurrentCellChanged += HandleGridCurrentCellChanged;
        _grid.CurrentCellDirtyStateChanged += HandleGridDirtyStateChanged;
        _grid.DataError += HandleGridDataError;
        _grid.EditingControlShowing += HandleGridEditingControlShowing;
        _grid.SelectionChanged += HandleGridSelectionChanged;
        _grid.DragDrop += HandleGridDragDrop;
        _grid.DragOver += HandleGridDragOver;
        _grid.DragLeave += HandleGridDragLeave;
        _grid.Paint += HandleGridPaint;
        _grid.KeyDown += HandleGridKeyDown;
        _grid.MouseDown += HandleGridMouseDown;
        _grid.MouseMove += HandleGridMouseMove;
        // 
        // _colMarker
        // 
        _colMarker.HeaderText = "";
        _colMarker.Name = "_colMarker";
        _colMarker.ReadOnly = true;
        _colMarker.Resizable = DataGridViewTriState.False;
        _colMarker.SortMode = DataGridViewColumnSortMode.NotSortable;
        _colMarker.Width = 40;
        // 
        // _colName
        // 
        _colName.HeaderText = "Column Name";
        _colName.Name = "_colName";
        _colName.SortMode = DataGridViewColumnSortMode.NotSortable;
        _colName.Width = 190;
        // 
        // _colType
        // 
        _colType.DisplayStyle = DataGridViewComboBoxDisplayStyle.Nothing;
        _colType.DropDownWidth = 260;
        _colType.FlatStyle = FlatStyle.Flat;
        _colType.HeaderText = "Data Type";
        _colType.Name = "_colType";
        _colType.Width = 210;
        // 
        // _colLength
        // 
        _colLength.HeaderText = "Length";
        _colLength.Name = "_colLength";
        _colLength.SortMode = DataGridViewColumnSortMode.NotSortable;
        _colLength.Width = 80;
        // 
        // _colNull
        // 
        _colNull.HeaderText = "Allow Null";
        _colNull.Name = "_colNull";
        _colNull.Width = 84;
        // 
        // _colDefault
        // 
        _colDefault.HeaderText = "Default Value";
        _colDefault.Name = "_colDefault";
        _colDefault.SortMode = DataGridViewColumnSortMode.NotSortable;
        _colDefault.Width = 150;
        // 
        // _colDescription
        // 
        _colDescription.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
        _colDescription.HeaderText = "Description";
        _colDescription.MinimumWidth = 120;
        _colDescription.Name = "_colDescription";
        _colDescription.SortMode = DataGridViewColumnSortMode.NotSortable;
        // 
        // _propsPanel
        // 
        _propsPanel.BackColor = SystemColors.Control;
        _propsPanel.Controls.Add(_propsLayout);
        _propsPanel.Controls.Add(_propsDivider);
        _propsPanel.Dock = DockStyle.Right;
        _propsPanel.Location = new Point(662, 0);
        _propsPanel.Name = "_propsPanel";
        _propsPanel.Size = new Size(310, 490);
        _propsPanel.TabIndex = 1;
        // 
        // _propsLayout
        // 
        _propsLayout.AutoScroll = true;
        _propsLayout.ColumnCount = 4;
        _propsLayout.ColumnStyles.Add(new ColumnStyle());
        _propsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        _propsLayout.ColumnStyles.Add(new ColumnStyle());
        _propsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        _propsLayout.Controls.Add(_propTitle, 0, 0);
        _propsLayout.Controls.Add(_propHint, 0, 1);
        _propsLayout.Controls.Add(_lengthLabel, 0, 2);
        _propsLayout.Controls.Add(_lengthRow, 0, 3);
        _propsLayout.Controls.Add(_identityBox, 0, 4);
        _propsLayout.Controls.Add(_seedLabel, 0, 5);
        _propsLayout.Controls.Add(_seedBox, 1, 5);
        _propsLayout.Controls.Add(_stepLabel, 2, 5);
        _propsLayout.Controls.Add(_stepBox, 3, 5);
        _propsLayout.Controls.Add(_defaultLabel, 0, 6);
        _propsLayout.Controls.Add(_defaultBox, 0, 7);
        _propsLayout.Controls.Add(_notesLabel, 0, 8);
        _propsLayout.Controls.Add(_notesBox, 0, 9);
        _propsLayout.Dock = DockStyle.Fill;
        _propsLayout.Location = new Point(1, 0);
        _propsLayout.Name = "_propsLayout";
        _propsLayout.Padding = new Padding(14, 12, 14, 12);
        _propsLayout.RowCount = 10;
        _propsLayout.RowStyles.Add(new RowStyle());
        _propsLayout.RowStyles.Add(new RowStyle());
        _propsLayout.RowStyles.Add(new RowStyle());
        _propsLayout.RowStyles.Add(new RowStyle());
        _propsLayout.RowStyles.Add(new RowStyle());
        _propsLayout.RowStyles.Add(new RowStyle());
        _propsLayout.RowStyles.Add(new RowStyle());
        _propsLayout.RowStyles.Add(new RowStyle());
        _propsLayout.RowStyles.Add(new RowStyle());
        _propsLayout.RowStyles.Add(new RowStyle());
        _propsLayout.Size = new Size(309, 490);
        _propsLayout.TabIndex = 0;
        // 
        // _propTitle
        // 
        _propTitle.Anchor = AnchorStyles.Left;
        _propTitle.AutoSize = true;
        _propsLayout.SetColumnSpan(_propTitle, 4);
        _propTitle.Font = new Font("Segoe UI", 9.75F, FontStyle.Bold);
        _propTitle.Location = new Point(14, 12);
        _propTitle.Margin = new Padding(0, 0, 0, 4);
        _propTitle.Name = "_propTitle";
        _propTitle.Size = new Size(123, 17);
        _propTitle.TabIndex = 0;
        _propTitle.Text = "Column properties";
        // 
        // _propHint
        // 
        _propHint.AutoSize = true;
        _propsLayout.SetColumnSpan(_propHint, 4);
        _propHint.ForeColor = SystemColors.GrayText;
        _propHint.Location = new Point(14, 33);
        _propHint.Margin = new Padding(0, 0, 0, 10);
        _propHint.MaximumSize = new Size(270, 0);
        _propHint.Name = "_propHint";
        _propHint.Size = new Size(0, 17);
        _propHint.TabIndex = 1;
        // 
        // _lengthLabel
        // 
        _lengthLabel.AutoSize = true;
        _propsLayout.SetColumnSpan(_lengthLabel, 4);
        _lengthLabel.ForeColor = SystemColors.GrayText;
        _lengthLabel.Location = new Point(14, 70);
        _lengthLabel.Margin = new Padding(0, 10, 0, 3);
        _lengthLabel.Name = "_lengthLabel";
        _lengthLabel.Size = new Size(47, 17);
        _lengthLabel.TabIndex = 2;
        _lengthLabel.Text = "Length";
        // 
        // _lengthRow
        // 
        _lengthRow.AutoSize = true;
        _propsLayout.SetColumnSpan(_lengthRow, 4);
        _lengthRow.Controls.Add(_lengthBox);
        _lengthRow.Controls.Add(_maxBox);
        _lengthRow.Location = new Point(14, 90);
        _lengthRow.Margin = new Padding(0);
        _lengthRow.Name = "_lengthRow";
        _lengthRow.Size = new Size(232, 32);
        _lengthRow.TabIndex = 3;
        _lengthRow.WrapContents = false;
        // 
        // _lengthBox
        // 
        _lengthBox.AccessibleName = "Length";
        _lengthBox.Location = new Point(3, 3);
        _lengthBox.Maximum = new decimal(new int[] { 1000000, 0, 0, 0 });
        _lengthBox.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
        _lengthBox.Name = "_lengthBox";
        _lengthBox.Size = new Size(100, 26);
        _lengthBox.TabIndex = 0;
        _lengthBox.Value = new decimal(new int[] { 255, 0, 0, 0 });
        _lengthBox.VisualStylesMode = VisualStylesMode.Latest;
        _lengthBox.ValueChanged += HandleLengthChanged;
        // 
        // _maxBox
        // 
        _maxBox.AccessibleName = "No length limit";
        _maxBox.AutoSize = true;
        _maxBox.Location = new Point(118, 4);
        _maxBox.Margin = new Padding(12, 4, 0, 0);
        _maxBox.Name = "_maxBox";
        _maxBox.Size = new Size(114, 21);
        _maxBox.TabIndex = 1;
        _maxBox.Text = "MAX (no limit)";
        _maxBox.VisualStylesMode = VisualStylesMode.Latest;
        _maxBox.CheckedChanged += HandleMaxChanged;
        // 
        // _identityBox
        // 
        _identityBox.AccessibleName = "Identity";
        _identityBox.AutoSize = true;
        _propsLayout.SetColumnSpan(_identityBox, 4);
        _identityBox.Location = new Point(14, 134);
        _identityBox.Margin = new Padding(0, 12, 0, 2);
        _identityBox.Name = "_identityBox";
        _identityBox.Size = new Size(167, 21);
        _identityBox.TabIndex = 4;
        _identityBox.Text = "Identity (numbers itself)";
        _identityBox.VisualStylesMode = VisualStylesMode.Latest;
        _identityBox.CheckedChanged += HandleIdentityChanged;
        // 
        // _seedLabel
        // 
        _seedLabel.Anchor = AnchorStyles.Left;
        _seedLabel.AutoSize = true;
        _seedLabel.ForeColor = SystemColors.GrayText;
        _seedLabel.Location = new Point(14, 164);
        _seedLabel.Margin = new Padding(0, 0, 6, 0);
        _seedLabel.Name = "_seedLabel";
        _seedLabel.Size = new Size(37, 17);
        _seedLabel.TabIndex = 5;
        _seedLabel.Text = "Seed";
        // 
        // _seedBox
        // 
        _seedBox.AccessibleName = "Identity seed";
        _seedBox.Dock = DockStyle.Fill;
        _seedBox.Location = new Point(60, 160);
        _seedBox.Maximum = new decimal(new int[] { -727379969, 232, 0, 0 });
        _seedBox.Minimum = new decimal(new int[] { -727379969, 232, 0, int.MinValue });
        _seedBox.Name = "_seedBox";
        _seedBox.Size = new Size(89, 26);
        _seedBox.TabIndex = 6;
        _seedBox.Value = new decimal(new int[] { 1, 0, 0, 0 });
        _seedBox.VisualStylesMode = VisualStylesMode.Latest;
        _seedBox.ValueChanged += HandleSeedChanged;
        // 
        // _stepLabel
        // 
        _stepLabel.Anchor = AnchorStyles.Left;
        _stepLabel.AutoSize = true;
        _stepLabel.ForeColor = SystemColors.GrayText;
        _stepLabel.Location = new Point(160, 164);
        _stepLabel.Margin = new Padding(8, 0, 6, 0);
        _stepLabel.Name = "_stepLabel";
        _stepLabel.Size = new Size(34, 17);
        _stepLabel.TabIndex = 7;
        _stepLabel.Text = "Step";
        // 
        // _stepBox
        // 
        _stepBox.AccessibleName = "Identity step";
        _stepBox.Dock = DockStyle.Fill;
        _stepBox.Location = new Point(203, 160);
        _stepBox.Maximum = new decimal(new int[] { -727379969, 232, 0, 0 });
        _stepBox.Minimum = new decimal(new int[] { -727379969, 232, 0, int.MinValue });
        _stepBox.Name = "_stepBox";
        _stepBox.Size = new Size(89, 26);
        _stepBox.TabIndex = 8;
        _stepBox.Value = new decimal(new int[] { 1, 0, 0, 0 });
        _stepBox.VisualStylesMode = VisualStylesMode.Latest;
        _stepBox.ValueChanged += HandleStepChanged;
        // 
        // _defaultLabel
        // 
        _defaultLabel.AutoSize = true;
        _propsLayout.SetColumnSpan(_defaultLabel, 4);
        _defaultLabel.ForeColor = SystemColors.GrayText;
        _defaultLabel.Location = new Point(14, 199);
        _defaultLabel.Margin = new Padding(0, 10, 0, 3);
        _defaultLabel.Name = "_defaultLabel";
        _defaultLabel.Size = new Size(83, 17);
        _defaultLabel.TabIndex = 9;
        _defaultLabel.Text = "Default value";
        // 
        // _defaultBox
        // 
        _defaultBox.AccessibleName = "Default value";
        _propsLayout.SetColumnSpan(_defaultBox, 4);
        _defaultBox.Dock = DockStyle.Fill;
        _defaultBox.Location = new Point(17, 222);
        _defaultBox.Name = "_defaultBox";
        _defaultBox.PlaceholderText = "None";
        _defaultBox.Size = new Size(275, 28);
        _defaultBox.TabIndex = 10;
        _defaultBox.VisualStylesMode = VisualStylesMode.Latest;
        _defaultBox.TextChanged += HandleDefaultChanged;
        // 
        // _notesLabel
        // 
        _notesLabel.AutoSize = true;
        _propsLayout.SetColumnSpan(_notesLabel, 4);
        _notesLabel.ForeColor = SystemColors.GrayText;
        _notesLabel.Location = new Point(14, 263);
        _notesLabel.Margin = new Padding(0, 10, 0, 3);
        _notesLabel.Name = "_notesLabel";
        _notesLabel.Size = new Size(74, 17);
        _notesLabel.TabIndex = 11;
        _notesLabel.Text = "Description";
        // 
        // _notesBox
        // 
        _notesBox.AcceptsReturn = true;
        _notesBox.AccessibleName = "Column description";
        _propsLayout.SetColumnSpan(_notesBox, 4);
        _notesBox.Dock = DockStyle.Fill;
        _notesBox.Location = new Point(17, 286);
        _notesBox.Multiline = true;
        _notesBox.Name = "_notesBox";
        _notesBox.PlaceholderText = "What is stored in this column?";
        _notesBox.ScrollBars = ScrollBars.Vertical;
        _notesBox.Size = new Size(275, 189);
        _notesBox.TabIndex = 12;
        _notesBox.VisualStylesMode = VisualStylesMode.Latest;
        _notesBox.TextChanged += HandleNotesChanged;
        // 
        // _propsDivider
        // 
        _propsDivider.BackColor = SystemColors.ControlDark;
        _propsDivider.Dock = DockStyle.Left;
        _propsDivider.Location = new Point(0, 0);
        _propsDivider.Name = "_propsDivider";
        _propsDivider.Size = new Size(1, 490);
        _propsDivider.TabIndex = 1;
        // 
        // _keysPage
        // 
        _keysPage.BackColor = SystemColors.Control;
        _keysPage.Controls.Add(_indexEditor);
        _keysPage.Controls.Add(_indexLeft);
        _keysPage.Controls.Add(_indexHeading);
        _keysPage.Controls.Add(_pkGroup);
        _keysPage.Location = new Point(4, 26);
        _keysPage.Name = "_keysPage";
        _keysPage.Padding = new Padding(10);
        _keysPage.Size = new Size(972, 492);
        _keysPage.TabIndex = 1;
        _keysPage.Text = "Indexes && Keys";
        // 
        // _indexEditor
        // 
        _indexEditor.Controls.Add(_indexColumns);
        _indexEditor.Controls.Add(_indexOrderLabel);
        _indexEditor.Controls.Add(_indexColumnsLabel);
        _indexEditor.Controls.Add(_indexUniqueBox);
        _indexEditor.Controls.Add(_indexNameBox);
        _indexEditor.Controls.Add(_indexNameLabel);
        _indexEditor.Controls.Add(_indexEmpty);
        _indexEditor.Dock = DockStyle.Fill;
        _indexEditor.Location = new Point(270, 102);
        _indexEditor.Name = "_indexEditor";
        _indexEditor.Size = new Size(692, 380);
        _indexEditor.TabIndex = 0;
        // 
        // _indexColumns
        // 
        _indexColumns.AccessibleName = "Index columns";
        _indexColumns.BorderStyle = BorderStyle.FixedSingle;
        _indexColumns.CheckOnClick = true;
        _indexColumns.Dock = DockStyle.Fill;
        _indexColumns.IntegralHeight = false;
        _indexColumns.Location = new Point(0, 148);
        _indexColumns.Name = "_indexColumns";
        _indexColumns.Size = new Size(692, 204);
        _indexColumns.TabIndex = 0;
        _indexColumns.ItemCheck += HandleIndexColumnCheck;
        // 
        // _indexOrderLabel
        // 
        _indexOrderLabel.AutoEllipsis = true;
        _indexOrderLabel.Dock = DockStyle.Bottom;
        _indexOrderLabel.ForeColor = SystemColors.GrayText;
        _indexOrderLabel.Location = new Point(0, 352);
        _indexOrderLabel.Name = "_indexOrderLabel";
        _indexOrderLabel.Size = new Size(692, 28);
        _indexOrderLabel.TabIndex = 1;
        _indexOrderLabel.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // _indexColumnsLabel
        // 
        _indexColumnsLabel.Dock = DockStyle.Top;
        _indexColumnsLabel.ForeColor = SystemColors.GrayText;
        _indexColumnsLabel.Location = new Point(0, 122);
        _indexColumnsLabel.Name = "_indexColumnsLabel";
        _indexColumnsLabel.Size = new Size(692, 26);
        _indexColumnsLabel.TabIndex = 2;
        _indexColumnsLabel.Text = "Columns - check them in the order the index should use them";
        _indexColumnsLabel.TextAlign = ContentAlignment.BottomLeft;
        // 
        // _indexUniqueBox
        // 
        _indexUniqueBox.AccessibleName = "Unique";
        _indexUniqueBox.Dock = DockStyle.Top;
        _indexUniqueBox.Location = new Point(0, 92);
        _indexUniqueBox.Name = "_indexUniqueBox";
        _indexUniqueBox.Size = new Size(692, 30);
        _indexUniqueBox.TabIndex = 3;
        _indexUniqueBox.Text = "Unique - no two rows may have the same values";
        _indexUniqueBox.CheckedChanged += HandleIndexUniqueChanged;
        // 
        // _indexNameBox
        // 
        _indexNameBox.AccessibleName = "Index name";
        _indexNameBox.Dock = DockStyle.Top;
        _indexNameBox.Location = new Point(0, 64);
        _indexNameBox.MaxLength = 128;
        _indexNameBox.Name = "_indexNameBox";
        _indexNameBox.Size = new Size(692, 28);
        _indexNameBox.TabIndex = 4;
        _indexNameBox.VisualStylesMode = VisualStylesMode.Latest;
        _indexNameBox.TextChanged += HandleIndexNameChanged;
        // 
        // _indexNameLabel
        // 
        _indexNameLabel.Dock = DockStyle.Top;
        _indexNameLabel.ForeColor = SystemColors.GrayText;
        _indexNameLabel.Location = new Point(0, 40);
        _indexNameLabel.Name = "_indexNameLabel";
        _indexNameLabel.Size = new Size(692, 24);
        _indexNameLabel.TabIndex = 5;
        _indexNameLabel.Text = "Name";
        _indexNameLabel.TextAlign = ContentAlignment.BottomLeft;
        // 
        // _indexEmpty
        // 
        _indexEmpty.Dock = DockStyle.Top;
        _indexEmpty.ForeColor = SystemColors.GrayText;
        _indexEmpty.Location = new Point(0, 0);
        _indexEmpty.Name = "_indexEmpty";
        _indexEmpty.Size = new Size(692, 40);
        _indexEmpty.TabIndex = 6;
        _indexEmpty.Text = "This table has no indexes. Click Add Index to make one.";
        _indexEmpty.TextAlign = ContentAlignment.MiddleLeft;
        _indexEmpty.Visible = false;
        // 
        // _indexLeft
        // 
        _indexLeft.Controls.Add(_indexList);
        _indexLeft.Controls.Add(_indexButtons);
        _indexLeft.Dock = DockStyle.Left;
        _indexLeft.Location = new Point(10, 102);
        _indexLeft.Name = "_indexLeft";
        _indexLeft.Padding = new Padding(0, 0, 12, 0);
        _indexLeft.Size = new Size(260, 380);
        _indexLeft.TabIndex = 1;
        // 
        // _indexList
        // 
        _indexList.AccessibleName = "Indexes";
        _indexList.BorderStyle = BorderStyle.FixedSingle;
        _indexList.Dock = DockStyle.Fill;
        _indexList.IntegralHeight = false;
        _indexList.Location = new Point(0, 0);
        _indexList.Name = "_indexList";
        _indexList.Size = new Size(248, 342);
        _indexList.TabIndex = 0;
        _indexList.SelectedIndexChanged += HandleIndexListChanged;
        // 
        // _indexButtons
        // 
        _indexButtons.Controls.Add(_indexAddButton);
        _indexButtons.Controls.Add(_indexRemoveButton);
        _indexButtons.Dock = DockStyle.Bottom;
        _indexButtons.Location = new Point(0, 342);
        _indexButtons.Name = "_indexButtons";
        _indexButtons.Padding = new Padding(0, 6, 0, 0);
        _indexButtons.Size = new Size(248, 38);
        _indexButtons.TabIndex = 1;
        // 
        // _indexAddButton
        // 
        _indexAddButton.Anchor = AnchorStyles.Left;
        _indexAddButton.AutoSize = true;
        _indexAddButton.Location = new Point(3, 9);
        _indexAddButton.Name = "_indexAddButton";
        _indexAddButton.Size = new Size(85, 35);
        _indexAddButton.TabIndex = 0;
        _indexAddButton.Text = "Add Index";
        _indexAddButton.Click += HandleAddIndexClick;
        // 
        // _indexRemoveButton
        // 
        _indexRemoveButton.Anchor = AnchorStyles.Left;
        _indexRemoveButton.AutoSize = true;
        _indexRemoveButton.Location = new Point(94, 9);
        _indexRemoveButton.Name = "_indexRemoveButton";
        _indexRemoveButton.Size = new Size(75, 35);
        _indexRemoveButton.TabIndex = 1;
        _indexRemoveButton.Text = "Remove";
        _indexRemoveButton.Click += HandleRemoveIndexClick;
        // 
        // _indexHeading
        // 
        _indexHeading.Dock = DockStyle.Top;
        _indexHeading.Font = new Font("Segoe UI", 9.75F, FontStyle.Bold);
        _indexHeading.Location = new Point(10, 72);
        _indexHeading.Name = "_indexHeading";
        _indexHeading.Size = new Size(952, 30);
        _indexHeading.TabIndex = 2;
        _indexHeading.Text = "Indexes and unique keys";
        _indexHeading.TextAlign = ContentAlignment.BottomLeft;
        // 
        // _pkGroup
        // 
        _pkGroup.ColumnCount = 2;
        _pkGroup.ColumnStyles.Add(new ColumnStyle());
        _pkGroup.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _pkGroup.Controls.Add(_pkLabel, 0, 0);
        _pkGroup.Controls.Add(_pkNameBox, 1, 0);
        _pkGroup.Controls.Add(_pkColumnsLabel, 0, 1);
        _pkGroup.Dock = DockStyle.Top;
        _pkGroup.Location = new Point(10, 10);
        _pkGroup.Name = "_pkGroup";
        _pkGroup.RowCount = 2;
        _pkGroup.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
        _pkGroup.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        _pkGroup.Size = new Size(952, 62);
        _pkGroup.TabIndex = 3;
        // 
        // _pkLabel
        // 
        _pkLabel.Anchor = AnchorStyles.Left;
        _pkLabel.AutoSize = true;
        _pkLabel.Location = new Point(0, 6);
        _pkLabel.Margin = new Padding(0, 0, 10, 0);
        _pkLabel.Name = "_pkLabel";
        _pkLabel.Size = new Size(111, 17);
        _pkLabel.TabIndex = 0;
        _pkLabel.Text = "Primary key name";
        // 
        // _pkNameBox
        // 
        _pkNameBox.AccessibleName = "Primary key name";
        _pkNameBox.Anchor = AnchorStyles.Left;
        _pkNameBox.Location = new Point(124, 3);
        _pkNameBox.MaxLength = 128;
        _pkNameBox.Name = "_pkNameBox";
        _pkNameBox.Size = new Size(45, 28);
        _pkNameBox.TabIndex = 1;
        _pkNameBox.VisualStylesMode = VisualStylesMode.Latest;
        _pkNameBox.TextChanged += HandlePkNameChanged;
        // 
        // _pkColumnsLabel
        // 
        _pkColumnsLabel.Anchor = AnchorStyles.Left;
        _pkColumnsLabel.AutoSize = true;
        _pkGroup.SetColumnSpan(_pkColumnsLabel, 2);
        _pkColumnsLabel.ForeColor = SystemColors.GrayText;
        _pkColumnsLabel.Location = new Point(0, 39);
        _pkColumnsLabel.Margin = new Padding(0, 4, 0, 0);
        _pkColumnsLabel.Name = "_pkColumnsLabel";
        _pkColumnsLabel.Size = new Size(0, 17);
        _pkColumnsLabel.TabIndex = 2;
        // 
        // _relationsPage
        // 
        _relationsPage.BackColor = SystemColors.Control;
        _relationsPage.Controls.Add(_relationEditor);
        _relationsPage.Controls.Add(_relationLeft);
        _relationsPage.Location = new Point(4, 26);
        _relationsPage.Name = "_relationsPage";
        _relationsPage.Padding = new Padding(10);
        _relationsPage.Size = new Size(972, 492);
        _relationsPage.TabIndex = 2;
        _relationsPage.Text = "Relationships";
        // 
        // _relationEditor
        // 
        _relationEditor.Controls.Add(_mapGrid);
        _relationEditor.Controls.Add(_pairButtons);
        _relationEditor.Controls.Add(_mapHeading);
        _relationEditor.Controls.Add(_relationForm);
        _relationEditor.Controls.Add(_relationEmpty);
        _relationEditor.Dock = DockStyle.Fill;
        _relationEditor.Location = new Point(270, 10);
        _relationEditor.Name = "_relationEditor";
        _relationEditor.Size = new Size(692, 472);
        _relationEditor.TabIndex = 0;
        // 
        // _mapGrid
        // 
        _mapGrid.AccessibleName = "Matching columns";
        _mapGrid.AllowUserToAddRows = false;
        _mapGrid.AllowUserToDeleteRows = false;
        _mapGrid.AllowUserToResizeRows = false;
        _mapGrid.BackgroundColor = SystemColors.Window;
        _mapGrid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        dataGridViewCellStyle3.Alignment = DataGridViewContentAlignment.MiddleLeft;
        dataGridViewCellStyle3.BackColor = SystemColors.Control;
        dataGridViewCellStyle3.Font = new Font("Segoe UI", 9.75F, FontStyle.Bold);
        dataGridViewCellStyle3.ForeColor = SystemColors.ControlText;
        dataGridViewCellStyle3.SelectionBackColor = SystemColors.Control;
        dataGridViewCellStyle3.SelectionForeColor = SystemColors.HighlightText;
        dataGridViewCellStyle3.WrapMode = DataGridViewTriState.True;
        _mapGrid.ColumnHeadersDefaultCellStyle = dataGridViewCellStyle3;
        _mapGrid.ColumnHeadersHeight = 28;
        _mapGrid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        _mapGrid.Columns.AddRange(new DataGridViewColumn[] { _mapOwnColumn, _mapParentColumn });
        dataGridViewCellStyle4.Alignment = DataGridViewContentAlignment.MiddleLeft;
        dataGridViewCellStyle4.BackColor = SystemColors.Window;
        dataGridViewCellStyle4.Font = new Font("Segoe UI", 9.75F);
        dataGridViewCellStyle4.ForeColor = SystemColors.ControlText;
        dataGridViewCellStyle4.SelectionBackColor = Color.FromArgb(205, 225, 250);
        dataGridViewCellStyle4.SelectionForeColor = SystemColors.ControlText;
        dataGridViewCellStyle4.WrapMode = DataGridViewTriState.False;
        _mapGrid.DefaultCellStyle = dataGridViewCellStyle4;
        _mapGrid.Dock = DockStyle.Fill;
        _mapGrid.EnableHeadersVisualStyles = false;
        _mapGrid.GridColor = SystemColors.ControlLight;
        _mapGrid.Location = new Point(0, 204);
        _mapGrid.MultiSelect = false;
        _mapGrid.Name = "_mapGrid";
        _mapGrid.RowHeadersVisible = false;
        _mapGrid.RowTemplate.Height = 28;
        _mapGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _mapGrid.Size = new Size(692, 230);
        _mapGrid.TabIndex = 0;
        _mapGrid.VirtualMode = true;
        _mapGrid.CellValueNeeded += HandleMapValueNeeded;
        _mapGrid.CellValuePushed += HandleMapValuePushed;
        _mapGrid.CurrentCellDirtyStateChanged += HandleMapDirtyStateChanged;
        _mapGrid.DataError += HandleGridDataError;
        _mapGrid.EditingControlShowing += HandleGridEditingControlShowing;
        // 
        // _mapOwnColumn
        // 
        _mapOwnColumn.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
        _mapOwnColumn.DisplayStyle = DataGridViewComboBoxDisplayStyle.Nothing;
        _mapOwnColumn.FlatStyle = FlatStyle.Flat;
        _mapOwnColumn.HeaderText = "This table's column";
        _mapOwnColumn.Name = "_mapOwnColumn";
        // 
        // _mapParentColumn
        // 
        _mapParentColumn.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
        _mapParentColumn.DisplayStyle = DataGridViewComboBoxDisplayStyle.Nothing;
        _mapParentColumn.FlatStyle = FlatStyle.Flat;
        _mapParentColumn.HeaderText = "Parent column";
        _mapParentColumn.Name = "_mapParentColumn";
        // 
        // _pairButtons
        // 
        _pairButtons.Controls.Add(_pairAddButton);
        _pairButtons.Controls.Add(_pairRemoveButton);
        _pairButtons.Dock = DockStyle.Bottom;
        _pairButtons.Location = new Point(0, 434);
        _pairButtons.Name = "_pairButtons";
        _pairButtons.Padding = new Padding(0, 6, 0, 0);
        _pairButtons.Size = new Size(692, 38);
        _pairButtons.TabIndex = 1;
        // 
        // _pairAddButton
        // 
        _pairAddButton.AutoSize = true;
        _pairAddButton.Location = new Point(3, 9);
        _pairAddButton.Name = "_pairAddButton";
        _pairAddButton.Size = new Size(76, 35);
        _pairAddButton.TabIndex = 0;
        _pairAddButton.Text = "Add Pair";
        _pairAddButton.Click += HandleAddPairClick;
        // 
        // _pairRemoveButton
        // 
        _pairRemoveButton.AutoSize = true;
        _pairRemoveButton.Location = new Point(85, 9);
        _pairRemoveButton.Name = "_pairRemoveButton";
        _pairRemoveButton.Size = new Size(99, 35);
        _pairRemoveButton.TabIndex = 1;
        _pairRemoveButton.Text = "Remove Pair";
        _pairRemoveButton.Click += HandleRemovePairClick;
        // 
        // _mapHeading
        // 
        _mapHeading.Dock = DockStyle.Top;
        _mapHeading.Font = new Font("Segoe UI", 9.75F, FontStyle.Bold);
        _mapHeading.Location = new Point(0, 172);
        _mapHeading.Name = "_mapHeading";
        _mapHeading.Size = new Size(692, 32);
        _mapHeading.TabIndex = 2;
        _mapHeading.Text = "Columns that match";
        _mapHeading.TextAlign = ContentAlignment.BottomLeft;
        // 
        // _relationForm
        // 
        _relationForm.ColumnCount = 2;
        _relationForm.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170F));
        _relationForm.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _relationForm.Controls.Add(_relationNameLabel, 0, 0);
        _relationForm.Controls.Add(_relationNameBox, 1, 0);
        _relationForm.Controls.Add(_parentLabel, 0, 1);
        _relationForm.Controls.Add(_parentBox, 1, 1);
        _relationForm.Controls.Add(_deleteRuleLabel, 0, 2);
        _relationForm.Controls.Add(_deleteRuleBox, 1, 2);
        _relationForm.Controls.Add(_updateRuleLabel, 0, 3);
        _relationForm.Controls.Add(_updateRuleBox, 1, 3);
        _relationForm.Dock = DockStyle.Top;
        _relationForm.Location = new Point(0, 40);
        _relationForm.Name = "_relationForm";
        _relationForm.RowCount = 4;
        _relationForm.RowStyles.Add(new RowStyle(SizeType.Absolute, 33F));
        _relationForm.RowStyles.Add(new RowStyle(SizeType.Absolute, 33F));
        _relationForm.RowStyles.Add(new RowStyle(SizeType.Absolute, 33F));
        _relationForm.RowStyles.Add(new RowStyle(SizeType.Absolute, 33F));
        _relationForm.Size = new Size(692, 132);
        _relationForm.TabIndex = 3;
        // 
        // _relationNameLabel
        // 
        _relationNameLabel.Anchor = AnchorStyles.Left;
        _relationNameLabel.AutoSize = true;
        _relationNameLabel.ForeColor = SystemColors.GrayText;
        _relationNameLabel.Location = new Point(3, 8);
        _relationNameLabel.Name = "_relationNameLabel";
        _relationNameLabel.Size = new Size(43, 17);
        _relationNameLabel.TabIndex = 0;
        _relationNameLabel.Text = "Name";
        // 
        // _relationNameBox
        // 
        _relationNameBox.AccessibleName = "Relationship name";
        _relationNameBox.Dock = DockStyle.Fill;
        _relationNameBox.Location = new Point(173, 3);
        _relationNameBox.MaxLength = 128;
        _relationNameBox.Name = "_relationNameBox";
        _relationNameBox.Size = new Size(516, 28);
        _relationNameBox.TabIndex = 1;
        _relationNameBox.VisualStylesMode = VisualStylesMode.Latest;
        _relationNameBox.TextChanged += HandleRelationNameChanged;
        // 
        // _parentLabel
        // 
        _parentLabel.Anchor = AnchorStyles.Left;
        _parentLabel.AutoSize = true;
        _parentLabel.ForeColor = SystemColors.GrayText;
        _parentLabel.Location = new Point(3, 41);
        _parentLabel.Name = "_parentLabel";
        _parentLabel.Size = new Size(78, 17);
        _parentLabel.TabIndex = 2;
        _parentLabel.Text = "Parent table";
        // 
        // _parentBox
        // 
        _parentBox.AccessibleName = "Parent table";
        _parentBox.Dock = DockStyle.Fill;
        _parentBox.DropDownStyle = ComboBoxStyle.DropDownList;
        _parentBox.Location = new Point(173, 36);
        _parentBox.Name = "_parentBox";
        _parentBox.Size = new Size(516, 28);
        _parentBox.TabIndex = 3;
        _parentBox.VisualStylesMode = VisualStylesMode.Latest;
        _parentBox.SelectedIndexChanged += HandleParentChanged;
        // 
        // _deleteRuleLabel
        // 
        _deleteRuleLabel.Anchor = AnchorStyles.Left;
        _deleteRuleLabel.AutoSize = true;
        _deleteRuleLabel.ForeColor = SystemColors.GrayText;
        _deleteRuleLabel.Location = new Point(3, 66);
        _deleteRuleLabel.Name = "_deleteRuleLabel";
        _deleteRuleLabel.Size = new Size(137, 33);
        _deleteRuleLabel.TabIndex = 4;
        _deleteRuleLabel.Text = "When a parent row is deleted";
        // 
        // _deleteRuleBox
        // 
        _deleteRuleBox.AccessibleName = "When a parent row is deleted";
        _deleteRuleBox.Dock = DockStyle.Fill;
        _deleteRuleBox.DropDownStyle = ComboBoxStyle.DropDownList;
        _deleteRuleBox.Location = new Point(173, 69);
        _deleteRuleBox.Name = "_deleteRuleBox";
        _deleteRuleBox.Size = new Size(516, 28);
        _deleteRuleBox.TabIndex = 5;
        _deleteRuleBox.VisualStylesMode = VisualStylesMode.Latest;
        _deleteRuleBox.SelectedIndexChanged += HandleDeleteRuleChanged;
        // 
        // _updateRuleLabel
        // 
        _updateRuleLabel.Anchor = AnchorStyles.Left;
        _updateRuleLabel.AutoSize = true;
        _updateRuleLabel.ForeColor = SystemColors.GrayText;
        _updateRuleLabel.Location = new Point(3, 99);
        _updateRuleLabel.Name = "_updateRuleLabel";
        _updateRuleLabel.Size = new Size(121, 33);
        _updateRuleLabel.TabIndex = 6;
        _updateRuleLabel.Text = "When a parent key changes";
        // 
        // _updateRuleBox
        // 
        _updateRuleBox.AccessibleName = "When a parent key changes";
        _updateRuleBox.Dock = DockStyle.Fill;
        _updateRuleBox.DropDownStyle = ComboBoxStyle.DropDownList;
        _updateRuleBox.Location = new Point(173, 102);
        _updateRuleBox.Name = "_updateRuleBox";
        _updateRuleBox.Size = new Size(516, 28);
        _updateRuleBox.TabIndex = 7;
        _updateRuleBox.VisualStylesMode = VisualStylesMode.Latest;
        _updateRuleBox.SelectedIndexChanged += HandleUpdateRuleChanged;
        // 
        // _relationEmpty
        // 
        _relationEmpty.Dock = DockStyle.Top;
        _relationEmpty.ForeColor = SystemColors.GrayText;
        _relationEmpty.Location = new Point(0, 0);
        _relationEmpty.Name = "_relationEmpty";
        _relationEmpty.Size = new Size(692, 40);
        _relationEmpty.TabIndex = 4;
        _relationEmpty.Text = "This table has no relationships. Click Add Relationship to link it to another table.";
        _relationEmpty.TextAlign = ContentAlignment.MiddleLeft;
        _relationEmpty.Visible = false;
        // 
        // _relationLeft
        // 
        _relationLeft.Controls.Add(_relationList);
        _relationLeft.Controls.Add(_relationButtons);
        _relationLeft.Dock = DockStyle.Left;
        _relationLeft.Location = new Point(10, 10);
        _relationLeft.Name = "_relationLeft";
        _relationLeft.Padding = new Padding(0, 0, 12, 0);
        _relationLeft.Size = new Size(260, 472);
        _relationLeft.TabIndex = 1;
        // 
        // _relationList
        // 
        _relationList.AccessibleName = "Relationships";
        _relationList.BorderStyle = BorderStyle.FixedSingle;
        _relationList.Dock = DockStyle.Fill;
        _relationList.IntegralHeight = false;
        _relationList.Location = new Point(0, 0);
        _relationList.Name = "_relationList";
        _relationList.Size = new Size(248, 434);
        _relationList.TabIndex = 0;
        _relationList.SelectedIndexChanged += HandleRelationListChanged;
        // 
        // _relationButtons
        // 
        _relationButtons.Controls.Add(_relationAddButton);
        _relationButtons.Controls.Add(_relationRemoveButton);
        _relationButtons.Dock = DockStyle.Bottom;
        _relationButtons.Location = new Point(0, 434);
        _relationButtons.Name = "_relationButtons";
        _relationButtons.Padding = new Padding(0, 6, 0, 0);
        _relationButtons.Size = new Size(248, 38);
        _relationButtons.TabIndex = 1;
        // 
        // _relationAddButton
        // 
        _relationAddButton.AutoSize = true;
        _relationAddButton.Location = new Point(3, 9);
        _relationAddButton.Name = "_relationAddButton";
        _relationAddButton.Size = new Size(125, 35);
        _relationAddButton.TabIndex = 0;
        _relationAddButton.Text = "Add Relationship";
        _relationAddButton.Click += HandleAddRelationClick;
        // 
        // _relationRemoveButton
        // 
        _relationRemoveButton.AutoSize = true;
        _relationRemoveButton.Location = new Point(134, 9);
        _relationRemoveButton.Name = "_relationRemoveButton";
        _relationRemoveButton.Size = new Size(75, 35);
        _relationRemoveButton.TabIndex = 1;
        _relationRemoveButton.Text = "Remove";
        _relationRemoveButton.Click += HandleRemoveRelationClick;
        // 
        // _previewPage
        // 
        _previewPage.BackColor = SystemColors.Window;
        _previewPage.Controls.Add(_preview);
        _previewPage.Controls.Add(_previewHint);
        _previewPage.Location = new Point(4, 26);
        _previewPage.Name = "_previewPage";
        _previewPage.Size = new Size(972, 492);
        _previewPage.TabIndex = 3;
        _previewPage.Text = "SQL Preview";
        // 
        // _preview
        // 
        _preview.AcceptsTab = true;
        _preview.BorderStyle = BorderStyle.None;
        _preview.Dock = DockStyle.Fill;
        _preview.Font = new Font("Consolas", 11F);
        _preview.HideSelection = false;
        _preview.Location = new Point(0, 26);
        _preview.Name = "_preview";
        _preview.ReadOnly = true;
        _preview.Size = new Size(972, 466);
        _preview.TabIndex = 0;
        _preview.Text = "";
        _preview.WordWrap = false;
        // 
        // _previewHint
        // 
        _previewHint.BackColor = SystemColors.Control;
        _previewHint.Dock = DockStyle.Top;
        _previewHint.ForeColor = SystemColors.GrayText;
        _previewHint.Location = new Point(0, 0);
        _previewHint.Name = "_previewHint";
        _previewHint.Padding = new Padding(10, 0, 0, 0);
        _previewHint.Size = new Size(972, 26);
        _previewHint.TabIndex = 1;
        _previewHint.Text = "This is the exact script that runs when you save.";
        _previewHint.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // _header
        // 
        _header.BackColor = SystemColors.Control;
        _header.ColumnCount = 4;
        _header.ColumnStyles.Add(new ColumnStyle());
        _header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 240F));
        _header.ColumnStyles.Add(new ColumnStyle());
        _header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _header.Controls.Add(_nameLabel, 0, 0);
        _header.Controls.Add(_nameBox, 1, 0);
        _header.Controls.Add(_descriptionLabel, 2, 0);
        _header.Controls.Add(_descriptionBox, 3, 0);
        _header.Dock = DockStyle.Top;
        _header.Location = new Point(0, 62);
        _header.Name = "_header";
        _header.Padding = new Padding(12, 8, 12, 6);
        _header.RowCount = 1;
        _header.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        _header.Size = new Size(980, 46);
        _header.TabIndex = 2;
        // 
        // _nameLabel
        // 
        _nameLabel.Anchor = AnchorStyles.Left;
        _nameLabel.AutoSize = true;
        _nameLabel.ForeColor = SystemColors.GrayText;
        _nameLabel.Location = new Point(12, 15);
        _nameLabel.Margin = new Padding(0, 0, 8, 0);
        _nameLabel.Name = "_nameLabel";
        _nameLabel.Size = new Size(75, 17);
        _nameLabel.TabIndex = 0;
        _nameLabel.Text = "Table name";
        // 
        // _nameBox
        // 
        _nameBox.AccessibleName = "Table name";
        _nameBox.Dock = DockStyle.Fill;
        _nameBox.Location = new Point(98, 11);
        _nameBox.MaxLength = 128;
        _nameBox.Name = "_nameBox";
        _nameBox.PlaceholderText = "Table name";
        _nameBox.Size = new Size(234, 28);
        _nameBox.TabIndex = 1;
        _nameBox.VisualStylesMode = VisualStylesMode.Latest;
        _nameBox.TextChanged += HandleTableNameChanged;
        // 
        // _descriptionLabel
        // 
        _descriptionLabel.Anchor = AnchorStyles.Left;
        _descriptionLabel.AutoSize = true;
        _descriptionLabel.ForeColor = SystemColors.GrayText;
        _descriptionLabel.Location = new Point(347, 15);
        _descriptionLabel.Margin = new Padding(12, 0, 8, 0);
        _descriptionLabel.Name = "_descriptionLabel";
        _descriptionLabel.Size = new Size(74, 17);
        _descriptionLabel.TabIndex = 2;
        _descriptionLabel.Text = "Description";
        // 
        // _descriptionBox
        // 
        _descriptionBox.AccessibleName = "Table description";
        _descriptionBox.Dock = DockStyle.Fill;
        _descriptionBox.Location = new Point(432, 11);
        _descriptionBox.Name = "_descriptionBox";
        _descriptionBox.PlaceholderText = "What is this table for?";
        _descriptionBox.Size = new Size(533, 28);
        _descriptionBox.TabIndex = 3;
        _descriptionBox.VisualStylesMode = VisualStylesMode.Latest;
        _descriptionBox.TextChanged += HandleTableDescriptionChanged;
        // 
        // _toolbar
        // 
        _toolbar.GripStyle = ToolStripGripStyle.Hidden;
        _toolbar.Items.AddRange(new ToolStripItem[] { _saveButton, _revertButton, _separator1, _undoButton, _redoButton, _separator2, _keyButton, _addButton, _deleteButton, _separator3, _upButton, _downButton, _separator4, _copyButton, _namingButton });
        _toolbar.Location = new Point(0, 30);
        _toolbar.Name = "_toolbar";
        _toolbar.Padding = new Padding(8, 3, 8, 3);
        _toolbar.RenderMode = ToolStripRenderMode.System;
        _toolbar.Size = new Size(980, 32);
        _toolbar.TabIndex = 3;
        _toolbar.VisualStylesMode = VisualStylesMode.Latest;
        // 
        // _saveButton
        // 
        _saveButton.AccessibleName = "Save";
        _saveButton.Name = "_saveButton";
        _saveButton.Padding = new Padding(4, 2, 4, 2);
        _saveButton.Size = new Size(43, 23);
        _saveButton.Text = "Save";
        _saveButton.ToolTipText = "Save the table (Ctrl+S).";
        _saveButton.Click += HandleSaveClick;
        // 
        // _revertButton
        // 
        _revertButton.AccessibleName = "Revert";
        _revertButton.Name = "_revertButton";
        _revertButton.Padding = new Padding(4, 2, 4, 2);
        _revertButton.Size = new Size(52, 23);
        _revertButton.Text = "Revert";
        _revertButton.ToolTipText = "Discard the changes made since the last save.";
        _revertButton.Click += HandleRevertClick;
        // 
        // _separator1
        // 
        _separator1.Name = "_separator1";
        _separator1.Size = new Size(6, 26);
        // 
        // _undoButton
        // 
        _undoButton.AccessibleName = "Undo";
        _undoButton.DisplayStyle = ToolStripItemDisplayStyle.Image;
        _undoButton.Name = "_undoButton";
        _undoButton.Padding = new Padding(4, 2, 4, 2);
        _undoButton.Size = new Size(23, 23);
        _undoButton.Text = "Undo";
        _undoButton.ToolTipText = "Undo (Ctrl+Z).";
        _undoButton.Click += HandleUndoClick;
        // 
        // _redoButton
        // 
        _redoButton.AccessibleName = "Redo";
        _redoButton.DisplayStyle = ToolStripItemDisplayStyle.Image;
        _redoButton.Name = "_redoButton";
        _redoButton.Padding = new Padding(4, 2, 4, 2);
        _redoButton.Size = new Size(23, 23);
        _redoButton.Text = "Redo";
        _redoButton.ToolTipText = "Redo (Ctrl+Y).";
        _redoButton.Click += HandleRedoClick;
        // 
        // _separator2
        // 
        _separator2.Name = "_separator2";
        _separator2.Size = new Size(6, 26);
        // 
        // _keyButton
        // 
        _keyButton.AccessibleName = "Primary Key";
        _keyButton.Name = "_keyButton";
        _keyButton.Padding = new Padding(4, 2, 4, 2);
        _keyButton.Size = new Size(82, 23);
        _keyButton.Text = "Primary Key";
        _keyButton.ToolTipText = "Make the selected columns the primary key, or remove it.";
        _keyButton.Click += HandleKeyClick;
        // 
        // _addButton
        // 
        _addButton.AccessibleName = "Add Column";
        _addButton.Name = "_addButton";
        _addButton.Padding = new Padding(4, 2, 4, 2);
        _addButton.Size = new Size(87, 23);
        _addButton.Text = "Add Column";
        _addButton.ToolTipText = "Add a column.";
        _addButton.Click += HandleAddColumnClick;
        // 
        // _deleteButton
        // 
        _deleteButton.AccessibleName = "Delete";
        _deleteButton.Name = "_deleteButton";
        _deleteButton.Padding = new Padding(4, 2, 4, 2);
        _deleteButton.Size = new Size(52, 23);
        _deleteButton.Text = "Delete";
        _deleteButton.ToolTipText = "Delete the selected columns (Delete).";
        _deleteButton.Click += HandleDeleteColumnClick;
        // 
        // _separator3
        // 
        _separator3.Name = "_separator3";
        _separator3.Size = new Size(6, 26);
        // 
        // _upButton
        // 
        _upButton.AccessibleName = "Move Up";
        _upButton.DisplayStyle = ToolStripItemDisplayStyle.Image;
        _upButton.Name = "_upButton";
        _upButton.Padding = new Padding(4, 2, 4, 2);
        _upButton.Size = new Size(23, 23);
        _upButton.Text = "Move Up";
        _upButton.ToolTipText = "Move the column up (Alt+Up).";
        _upButton.Click += HandleMoveUpClick;
        // 
        // _downButton
        // 
        _downButton.AccessibleName = "Move Down";
        _downButton.DisplayStyle = ToolStripItemDisplayStyle.Image;
        _downButton.Name = "_downButton";
        _downButton.Padding = new Padding(4, 2, 4, 2);
        _downButton.Size = new Size(23, 23);
        _downButton.Text = "Move Down";
        _downButton.ToolTipText = "Move the column down (Alt+Down).";
        _downButton.Click += HandleMoveDownClick;
        // 
        // _separator4
        // 
        _separator4.Name = "_separator4";
        _separator4.Size = new Size(6, 26);
        // 
        // _copyButton
        // 
        _copyButton.AccessibleName = "Copy Script";
        _copyButton.Name = "_copyButton";
        _copyButton.Padding = new Padding(4, 2, 4, 2);
        _copyButton.Size = new Size(80, 23);
        _copyButton.Text = "Copy Script";
        _copyButton.ToolTipText = "Copy the SQL that saving will run.";
        _copyButton.Click += HandleCopyScriptClick;
        // 
        // _namingButton
        // 
        _namingButton.AccessibleName = "Type names";
        _namingButton.Alignment = ToolStripItemAlignment.Right;
        _namingButton.DropDownItems.AddRange(new ToolStripItem[] { _sqlNamesItem, _dotNetNamesItem });
        _namingButton.Name = "_namingButton";
        _namingButton.Padding = new Padding(4, 2, 4, 2);
        _namingButton.Size = new Size(21, 23);
        _namingButton.ToolTipText = "Choose whether data types are shown with SQL names or .NET names.";
        // 
        // _sqlNamesItem
        // 
        _sqlNamesItem.Name = "_sqlNamesItem";
        _sqlNamesItem.Size = new Size(300, 22);
        _sqlNamesItem.Text = "SQL type names  (VARCHAR, INT, BIT ...)";
        _sqlNamesItem.Click += HandleSqlNamesClick;
        // 
        // _dotNetNamesItem
        // 
        _dotNetNamesItem.Name = "_dotNetNamesItem";
        _dotNetNamesItem.Size = new Size(300, 22);
        _dotNetNamesItem.Text = ".NET type names  (String, Int32, Boolean ...)";
        _dotNetNamesItem.Click += HandleDotNetNamesClick;
        // 
        // _banner
        // 
        _banner.BackColor = SystemColors.Highlight;
        _banner.Controls.Add(_bannerTitle);
        _banner.Controls.Add(_bannerState);
        _banner.Dock = DockStyle.Top;
        _banner.Location = new Point(0, 0);
        _banner.Name = "_banner";
        _banner.Size = new Size(980, 30);
        _banner.TabIndex = 4;
        // 
        // _bannerTitle
        // 
        _bannerTitle.Dock = DockStyle.Fill;
        _bannerTitle.Font = new Font("Segoe UI", 9.75F, FontStyle.Bold);
        _bannerTitle.ForeColor = SystemColors.HighlightText;
        _bannerTitle.Location = new Point(0, 0);
        _bannerTitle.Name = "_bannerTitle";
        _bannerTitle.Padding = new Padding(12, 0, 0, 0);
        _bannerTitle.Size = new Size(760, 30);
        _bannerTitle.TabIndex = 0;
        _bannerTitle.Text = "Table Designer";
        _bannerTitle.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // _bannerState
        // 
        _bannerState.Dock = DockStyle.Right;
        _bannerState.ForeColor = SystemColors.HighlightText;
        _bannerState.Location = new Point(760, 0);
        _bannerState.Name = "_bannerState";
        _bannerState.Padding = new Padding(0, 0, 12, 0);
        _bannerState.Size = new Size(220, 30);
        _bannerState.TabIndex = 1;
        _bannerState.TextAlign = ContentAlignment.MiddleRight;
        // 
        // _status
        // 
        _status.BackColor = SystemColors.Control;
        _status.Items.AddRange(new ToolStripItem[] { _statusSummary, _statusNote });
        _status.Location = new Point(0, 658);
        _status.Name = "_status";
        _status.Size = new Size(980, 22);
        _status.SizingGrip = false;
        _status.TabIndex = 5;
        // 
        // _statusSummary
        // 
        _statusSummary.Name = "_statusSummary";
        _statusSummary.Size = new Size(0, 17);
        // 
        // _statusNote
        // 
        _statusNote.ForeColor = SystemColors.GrayText;
        _statusNote.Name = "_statusNote";
        _statusNote.Size = new Size(962, 17);
        _statusNote.Spring = true;
        _statusNote.TextAlign = ContentAlignment.MiddleRight;
        // 
        // TableDesignerDialog
        // 
        AutoScaleDimensions = new SizeF(7F, 17F);
        AutoScaleMode = AutoScaleMode.Font;
        BackColor = SystemColors.Control;
        ClientSize = new Size(980, 680);
        Controls.Add(_tabs);
        Controls.Add(_infoBar);
        Controls.Add(_header);
        Controls.Add(_toolbar);
        Controls.Add(_banner);
        Controls.Add(_status);
        DoubleBuffered = true;
        Font = new Font("Segoe UI", 9.75F);
        FormRevealMode = FormRevealMode.Deferred;
        Icon = (Icon)resources.GetObject("$this.Icon");
        MinimumSize = new Size(760, 520);
        Name = "TableDesignerDialog";
        StartPosition = FormStartPosition.CenterScreen;
        VisualStylesMode = VisualStylesMode.Latest;
        _tabs.ResumeLayout(false);
        _columnsPage.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)_grid).EndInit();
        _propsPanel.ResumeLayout(false);
        _propsLayout.ResumeLayout(false);
        _propsLayout.PerformLayout();
        _lengthRow.ResumeLayout(false);
        _lengthRow.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)_lengthBox).EndInit();
        ((System.ComponentModel.ISupportInitialize)_seedBox).EndInit();
        ((System.ComponentModel.ISupportInitialize)_stepBox).EndInit();
        _keysPage.ResumeLayout(false);
        _indexEditor.ResumeLayout(false);
        _indexEditor.PerformLayout();
        _indexLeft.ResumeLayout(false);
        _indexButtons.ResumeLayout(false);
        _indexButtons.PerformLayout();
        _pkGroup.ResumeLayout(false);
        _pkGroup.PerformLayout();
        _relationsPage.ResumeLayout(false);
        _relationEditor.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)_mapGrid).EndInit();
        _pairButtons.ResumeLayout(false);
        _pairButtons.PerformLayout();
        _relationForm.ResumeLayout(false);
        _relationForm.PerformLayout();
        _relationLeft.ResumeLayout(false);
        _relationButtons.ResumeLayout(false);
        _relationButtons.PerformLayout();
        _previewPage.ResumeLayout(false);
        _header.ResumeLayout(false);
        _header.PerformLayout();
        _toolbar.ResumeLayout(false);
        _toolbar.PerformLayout();
        _banner.ResumeLayout(false);
        _status.ResumeLayout(false);
        _status.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private ToolTip _tips;
    private TabControl _tabs;
    private TabPage _columnsPage;
    private EditGridView _grid;
    private DataGridViewTextBoxColumn _colMarker;
    private DataGridViewTextBoxColumn _colName;
    private DataGridViewComboBoxColumn _colType;
    private DataGridViewTextBoxColumn _colLength;
    private DataGridViewCheckBoxColumn _colNull;
    private DataGridViewTextBoxColumn _colDefault;
    private DataGridViewTextBoxColumn _colDescription;
    private Panel _propsPanel;
    private TableLayoutPanel _propsLayout;
    private Label _propTitle;
    private Label _propHint;
    private Label _lengthLabel;
    private FlowLayoutPanel _lengthRow;
    private NumericUpDown _lengthBox;
    private CheckBox _maxBox;
    private CheckBox _identityBox;
    private Label _seedLabel;
    private NumericUpDown _seedBox;
    private Label _stepLabel;
    private NumericUpDown _stepBox;
    private Label _defaultLabel;
    private TextBox _defaultBox;
    private Label _notesLabel;
    private TextBox _notesBox;
    private Panel _propsDivider;
    private TabPage _keysPage;
    private Panel _indexEditor;
    private CheckedListBox _indexColumns;
    private Label _indexOrderLabel;
    private Label _indexColumnsLabel;
    private CheckBox _indexUniqueBox;
    private TextBox _indexNameBox;
    private Label _indexNameLabel;
    private Label _indexEmpty;
    private Panel _indexLeft;
    private ListBox _indexList;
    private FlowLayoutPanel _indexButtons;
    private Button _indexAddButton;
    private Button _indexRemoveButton;
    private Label _indexHeading;
    private TableLayoutPanel _pkGroup;
    private Label _pkLabel;
    private TextBox _pkNameBox;
    private Label _pkColumnsLabel;
    private TabPage _relationsPage;
    private Panel _relationEditor;
    private EditGridView _mapGrid;
    private DataGridViewComboBoxColumn _mapOwnColumn;
    private DataGridViewComboBoxColumn _mapParentColumn;
    private FlowLayoutPanel _pairButtons;
    private Button _pairAddButton;
    private Button _pairRemoveButton;
    private Label _mapHeading;
    private TableLayoutPanel _relationForm;
    private Label _relationNameLabel;
    private TextBox _relationNameBox;
    private Label _parentLabel;
    private ComboBox _parentBox;
    private Label _deleteRuleLabel;
    private ComboBox _deleteRuleBox;
    private Label _updateRuleLabel;
    private ComboBox _updateRuleBox;
    private Label _relationEmpty;
    private Panel _relationLeft;
    private ListBox _relationList;
    private FlowLayoutPanel _relationButtons;
    private Button _relationAddButton;
    private Button _relationRemoveButton;
    private TabPage _previewPage;
    private SqlSyntaxEditor _preview;
    private Label _previewHint;
    private Label _infoBar;
    private TableLayoutPanel _header;
    private Label _nameLabel;
    private TextBox _nameBox;
    private Label _descriptionLabel;
    private TextBox _descriptionBox;
    private ToolStrip _toolbar;
    private ToolStripButton _saveButton;
    private ToolStripButton _revertButton;
    private ToolStripSeparator _separator1;
    private ToolStripButton _undoButton;
    private ToolStripButton _redoButton;
    private ToolStripSeparator _separator2;
    private ToolStripButton _keyButton;
    private ToolStripButton _addButton;
    private ToolStripButton _deleteButton;
    private ToolStripSeparator _separator3;
    private ToolStripButton _upButton;
    private ToolStripButton _downButton;
    private ToolStripSeparator _separator4;
    private ToolStripButton _copyButton;
    private ToolStripDropDownButton _namingButton;
    private ToolStripMenuItem _sqlNamesItem;
    private ToolStripMenuItem _dotNetNamesItem;
    private Panel _banner;
    private Label _bannerTitle;
    private Label _bannerState;
    private StatusStrip _status;
    private ToolStripStatusLabel _statusSummary;
    private ToolStripStatusLabel _statusNote;
}
