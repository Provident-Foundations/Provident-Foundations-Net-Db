#nullable disable
namespace NetDb.Management.Studio.TableData;

partial class TableDataDialog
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
        _tips = new ToolTip(components) { ShowAlways = true };
        _grid = new Controls.EditGridView();
        _infoBar = new Label();
        _toolbar = new ToolStrip();
        _refreshButton = new ToolStripButton();
        _separator1 = new ToolStripSeparator();
        _editButton = new ToolStripButton();
        _addButton = new ToolStripButton();
        _deleteButton = new ToolStripButton();
        _separator2 = new ToolStripSeparator();
        _saveButton = new ToolStripButton();
        _revertButton = new ToolStripButton();
        _separator3 = new ToolStripSeparator();
        _nullButton = new ToolStripButton();
        _limitButton = new ToolStripDropDownButton();
        _limit200Item = new ToolStripMenuItem();
        _limit1000Item = new ToolStripMenuItem();
        _limit10000Item = new ToolStripMenuItem();
        _limit50000Item = new ToolStripMenuItem();
        _banner = new Panel();
        _bannerTitle = new Label();
        _bannerState = new Label();
        _status = new StatusStrip();
        _statusSummary = new ToolStripStatusLabel();
        _statusNote = new ToolStripStatusLabel();
        ((System.ComponentModel.ISupportInitialize)_grid).BeginInit();
        _toolbar.SuspendLayout();
        _banner.SuspendLayout();
        _status.SuspendLayout();
        SuspendLayout();
        // 
        // _grid
        // 
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.AllowUserToOrderColumns = false;
        _grid.AllowUserToResizeRows = false;
        _grid.AutoGenerateColumns = false;
        _grid.BackgroundColor = SystemColors.Window;
        _grid.BorderStyle = BorderStyle.None;
        _grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        _grid.ClipboardCopyMode = DataGridViewClipboardCopyMode.EnableWithAutoHeaderText;
        _grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
        _grid.ColumnHeadersDefaultCellStyle.BackColor = SystemColors.Control;
        _grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.75F, FontStyle.Bold);
        _grid.ColumnHeadersDefaultCellStyle.ForeColor = SystemColors.ControlText;
        _grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(4, 0, 0, 0);
        _grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = SystemColors.Control;
        _grid.ColumnHeadersHeight = 30;
        _grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        _grid.DefaultCellStyle.Padding = new Padding(4, 0, 0, 0);
        _grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(205, 225, 250);
        _grid.DefaultCellStyle.SelectionForeColor = SystemColors.ControlText;
        _grid.Dock = DockStyle.Fill;
        _grid.EditMode = DataGridViewEditMode.EditOnKeystrokeOrF2;
        _grid.EnableHeadersVisualStyles = false;
        _grid.GridColor = SystemColors.ControlLight;
        _grid.Name = "_grid";
        _grid.RowHeadersDefaultCellStyle.BackColor = SystemColors.Control;
        _grid.RowHeadersDefaultCellStyle.SelectionBackColor = SystemColors.Highlight;
        _grid.RowHeadersWidth = 26;
        _grid.RowHeadersWidthSizeMode = DataGridViewRowHeadersWidthSizeMode.DisableResizing;
        _grid.RowTemplate.Height = 28;
        _grid.SelectionMode = DataGridViewSelectionMode.RowHeaderSelect;
        _grid.ShowCellToolTips = true;
        _grid.StandardTab = false;
        _grid.VirtualMode = true;
        _grid.CellEndEdit += HandleCellEndEdit;
        _grid.CellFormatting += HandleCellFormatting;
        _grid.CellParsing += HandleCellParsing;
        _grid.CellValidating += HandleCellValidating;
        _grid.CellValueNeeded += HandleCellValueNeeded;
        _grid.CellValuePushed += HandleCellValuePushed;
        _grid.ColumnHeaderMouseClick += HandleColumnHeaderClick;
        _grid.CurrentCellChanged += HandleGridStateChanged;
        _grid.CurrentCellDirtyStateChanged += HandleCurrentCellDirtyStateChanged;
        _grid.DataError += HandleDataError;
        _grid.EditingControlShowing += HandleEditingControlShowing;
        _grid.RowErrorTextNeeded += HandleRowErrorTextNeeded;
        _grid.RowValidated += HandleRowValidated;
        _grid.SelectionChanged += HandleGridStateChanged;
        // 
        // _infoBar
        // 
        _infoBar.AutoEllipsis = true;
        _infoBar.BackColor = Color.FromArgb(253, 236, 236);
        _infoBar.Cursor = Cursors.Hand;
        _infoBar.Dock = DockStyle.Top;
        _infoBar.ForeColor = Color.FromArgb(200, 40, 40);
        _infoBar.Name = "_infoBar";
        _infoBar.Padding = new Padding(12, 0, 0, 0);
        _infoBar.Size = new Size(100, 28);
        _infoBar.TextAlign = ContentAlignment.MiddleLeft;
        _infoBar.Visible = false;
        _infoBar.Click += HandleInfoBarClick;
        _tips.SetToolTip(_infoBar, "Click to go to the row that could not be saved.");
        // 
        // _toolbar
        // 
        _toolbar.Dock = DockStyle.Top;
        _toolbar.GripStyle = ToolStripGripStyle.Hidden;
        _toolbar.ImageScalingSize = new Size(16, 16);
        _toolbar.Items.AddRange(new ToolStripItem[] { _refreshButton, _separator1, _editButton, _addButton, _deleteButton, _separator2, _saveButton, _revertButton, _separator3, _nullButton, _limitButton });
        _toolbar.Name = "_toolbar";
        _toolbar.Padding = new Padding(8, 3, 8, 3);
        _toolbar.RenderMode = ToolStripRenderMode.System;
        _toolbar.VisualStylesMode = VisualStylesMode.Latest;
        // 
        // _refreshButton
        // 
        _refreshButton.AccessibleName = "Refresh";
        _refreshButton.DisplayStyle = ToolStripItemDisplayStyle.ImageAndText;
        _refreshButton.Name = "_refreshButton";
        _refreshButton.Padding = new Padding(4, 2, 4, 2);
        _refreshButton.Text = "Refresh";
        _refreshButton.ToolTipText = "Read the rows again (F5).";
        _refreshButton.Click += HandleRefreshClick;
        // 
        // _separator1
        // 
        _separator1.Name = "_separator1";
        // 
        // _editButton
        // 
        _editButton.AccessibleName = "Edit";
        _editButton.DisplayStyle = ToolStripItemDisplayStyle.ImageAndText;
        _editButton.Name = "_editButton";
        _editButton.Padding = new Padding(4, 2, 4, 2);
        _editButton.Text = "Edit";
        _editButton.ToolTipText = "Turn editing on or off.";
        _editButton.Click += HandleEditClick;
        // 
        // _addButton
        // 
        _addButton.AccessibleName = "Add Row";
        _addButton.DisplayStyle = ToolStripItemDisplayStyle.ImageAndText;
        _addButton.Name = "_addButton";
        _addButton.Padding = new Padding(4, 2, 4, 2);
        _addButton.Text = "Add Row";
        _addButton.ToolTipText = "Move to the empty row at the end and start a new row (Insert).";
        _addButton.Click += HandleAddRowClick;
        // 
        // _deleteButton
        // 
        _deleteButton.AccessibleName = "Delete";
        _deleteButton.DisplayStyle = ToolStripItemDisplayStyle.ImageAndText;
        _deleteButton.Name = "_deleteButton";
        _deleteButton.Padding = new Padding(4, 2, 4, 2);
        _deleteButton.Text = "Delete";
        _deleteButton.ToolTipText = "Delete the selected rows (Delete). Select a row by clicking its header.";
        _deleteButton.Click += HandleDeleteClick;
        // 
        // _separator2
        // 
        _separator2.Name = "_separator2";
        // 
        // _saveButton
        // 
        _saveButton.AccessibleName = "Save";
        _saveButton.DisplayStyle = ToolStripItemDisplayStyle.ImageAndText;
        _saveButton.Name = "_saveButton";
        _saveButton.Padding = new Padding(4, 2, 4, 2);
        _saveButton.Text = "Save";
        _saveButton.ToolTipText = "Save the rows waiting to be saved (Ctrl+S). A row also saves when you move to another row.";
        _saveButton.Click += HandleSaveClick;
        // 
        // _revertButton
        // 
        _revertButton.AccessibleName = "Revert Row";
        _revertButton.DisplayStyle = ToolStripItemDisplayStyle.ImageAndText;
        _revertButton.Name = "_revertButton";
        _revertButton.Padding = new Padding(4, 2, 4, 2);
        _revertButton.Text = "Revert Row";
        _revertButton.ToolTipText = "Put the current row back as it is saved, or remove it if it is new.";
        _revertButton.Click += HandleRevertClick;
        // 
        // _separator3
        // 
        _separator3.Name = "_separator3";
        // 
        // _nullButton
        // 
        _nullButton.AccessibleName = "Set NULL";
        _nullButton.DisplayStyle = ToolStripItemDisplayStyle.ImageAndText;
        _nullButton.Name = "_nullButton";
        _nullButton.Padding = new Padding(4, 2, 4, 2);
        _nullButton.Text = "Set NULL";
        _nullButton.ToolTipText = "Set the selected cells to NULL (Ctrl+0).";
        _nullButton.Click += HandleNullClick;
        // 
        // _limitButton
        // 
        _limitButton.AccessibleName = "Row limit";
        _limitButton.Alignment = ToolStripItemAlignment.Right;
        _limitButton.DisplayStyle = ToolStripItemDisplayStyle.ImageAndText;
        _limitButton.DropDownItems.AddRange(new ToolStripItem[] { _limit200Item, _limit1000Item, _limit10000Item, _limit50000Item });
        _limitButton.Name = "RowLimit";
        _limitButton.Padding = new Padding(4, 2, 4, 2);
        _limitButton.ToolTipText = "Choose the most rows to show.";
        // 
        // _limit200Item
        // 
        _limit200Item.Name = "_limit200Item";
        _limit200Item.Tag = 200;
        _limit200Item.Text = "Show up to 200 rows";
        _limit200Item.Click += HandleLimitClick;
        // 
        // _limit1000Item
        // 
        _limit1000Item.Name = "_limit1000Item";
        _limit1000Item.Tag = 1000;
        _limit1000Item.Text = "Show up to 1,000 rows";
        _limit1000Item.Click += HandleLimitClick;
        // 
        // _limit10000Item
        // 
        _limit10000Item.Name = "_limit10000Item";
        _limit10000Item.Tag = 10000;
        _limit10000Item.Text = "Show up to 10,000 rows";
        _limit10000Item.Click += HandleLimitClick;
        // 
        // _limit50000Item
        // 
        _limit50000Item.Name = "_limit50000Item";
        _limit50000Item.Tag = 50000;
        _limit50000Item.Text = "Show up to 50,000 rows";
        _limit50000Item.Click += HandleLimitClick;
        // 
        // _banner
        // 
        _banner.BackColor = SystemColors.Highlight;
        _banner.Controls.Add(_bannerTitle);
        _banner.Controls.Add(_bannerState);
        _banner.Dock = DockStyle.Top;
        _banner.Name = "_banner";
        _banner.Size = new Size(100, 30);
        // 
        // _bannerTitle
        // 
        _bannerTitle.Dock = DockStyle.Fill;
        _bannerTitle.Font = new Font("Segoe UI", 9.75F, FontStyle.Bold);
        _bannerTitle.ForeColor = SystemColors.HighlightText;
        _bannerTitle.Name = "_bannerTitle";
        _bannerTitle.Padding = new Padding(12, 0, 0, 0);
        _bannerTitle.Text = "Table Data";
        _bannerTitle.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // _bannerState
        // 
        _bannerState.Dock = DockStyle.Right;
        _bannerState.ForeColor = SystemColors.HighlightText;
        _bannerState.Name = "_bannerState";
        _bannerState.Padding = new Padding(0, 0, 12, 0);
        _bannerState.Size = new Size(240, 30);
        _bannerState.TextAlign = ContentAlignment.MiddleRight;
        // 
        // _status
        // 
        _status.BackColor = SystemColors.Control;
        _status.Items.AddRange(new ToolStripItem[] { _statusSummary, _statusNote });
        _status.Name = "_status";
        _status.SizingGrip = false;
        // 
        // _statusSummary
        // 
        _statusSummary.Name = "_statusSummary";
        // 
        // _statusNote
        // 
        _statusNote.ForeColor = SystemColors.GrayText;
        _statusNote.Name = "_statusNote";
        _statusNote.Spring = true;
        _statusNote.TextAlign = ContentAlignment.MiddleRight;
        // 
        // TableDataDialog
        // 
        AutoScaleMode = AutoScaleMode.Font;
        BackColor = SystemColors.Control;
        ClientSize = new Size(960, 600);
        Controls.Add(_grid);
        Controls.Add(_infoBar);
        Controls.Add(_toolbar);
        Controls.Add(_banner);
        Controls.Add(_status);
        Font = new Font("Segoe UI", 9.75F);
        MinimumSize = new Size(560, 360);
        Name = "TableDataDialog";
        ((System.ComponentModel.ISupportInitialize)_grid).EndInit();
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
    private Controls.EditGridView _grid;
    private Label _infoBar;
    private ToolStrip _toolbar;
    private ToolStripButton _refreshButton;
    private ToolStripSeparator _separator1;
    private ToolStripButton _editButton;
    private ToolStripButton _addButton;
    private ToolStripButton _deleteButton;
    private ToolStripSeparator _separator2;
    private ToolStripButton _saveButton;
    private ToolStripButton _revertButton;
    private ToolStripSeparator _separator3;
    private ToolStripButton _nullButton;
    private ToolStripDropDownButton _limitButton;
    private ToolStripMenuItem _limit200Item;
    private ToolStripMenuItem _limit1000Item;
    private ToolStripMenuItem _limit10000Item;
    private ToolStripMenuItem _limit50000Item;
    private Panel _banner;
    private Label _bannerTitle;
    private Label _bannerState;
    private StatusStrip _status;
    private ToolStripStatusLabel _statusSummary;
    private ToolStripStatusLabel _statusNote;
}
