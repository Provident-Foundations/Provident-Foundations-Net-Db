using NetDb.Management.Studio.Controls;
using Provident.Foundations.WinForms.Controls;
using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using GlassPanel = NetDb.Management.Studio.Controls.GlassPanel;

namespace NetDb.Management.Studio;

public partial class AboutDialog
{
    private System.ComponentModel.IContainer components;

    #region Windows Form Designer generated code
    private void InitializeComponent()
    {
        components = new Container();
        DataGridViewCellStyle dataGridViewCellStyle3 = new DataGridViewCellStyle();
        DataGridViewCellStyle dataGridViewCellStyle4 = new DataGridViewCellStyle();
        MainLayoutTable = new TableLayoutPanel();
        HeaderPanel = new GlassPanel();
        LogoImage = new PictureBox();
        ApplicationNameLabel = new Label();
        TaglineLabel = new Label();
        CloseButton = new Button();
        ApplicationPanel = new Panel();
        VersionHeaderLabel = new Label();
        ApplicationInfoLayout = new TableLayoutPanel();
        ApplicationCaptionLabel = new Label();
        ApplicationValueLabel = new Label();
        VersionCaptionLabel = new Label();
        VersionValueLabel = new Label();
        EditionCaptionLabel = new Label();
        EditionValueLabel = new Label();
        ReleaseCaptionLabel = new Label();
        ReleaseValueLabel = new Label();
        ArchitectureCaptionLabel = new Label();
        ArchitectureValueLabel = new Label();
        FrameworkCaptionLabel = new Label();
        FrameworkValueLabel = new Label();
        ComponentsPanel = new Panel();
        ComponentsGrid = new DataGridView();
        nameDataGridViewTextBoxColumn = new DataGridViewTextBoxColumn();
        versionDataGridViewTextBoxColumn = new DataGridViewTextBoxColumn();
        componentInfoBindingSource = new BindingSource(components);
        ComponentsLabel = new Label();
        FooterPanel = new Panel();
        CopyrightLabel = new Label();
        LicenseLink = new LinkLabel();
        CopyInfoButton = new Button();
        OkButton = new Button();
        MainLayoutTable.SuspendLayout();
        HeaderPanel.SuspendLayout();
        ((ISupportInitialize)LogoImage).BeginInit();
        ApplicationPanel.SuspendLayout();
        ApplicationInfoLayout.SuspendLayout();
        ComponentsPanel.SuspendLayout();
        ((ISupportInitialize)ComponentsGrid).BeginInit();
        ((ISupportInitialize)componentInfoBindingSource).BeginInit();
        FooterPanel.SuspendLayout();
        SuspendLayout();
        // 
        // MainLayoutTable
        // 
        MainLayoutTable.BackColor = Color.FromArgb(8, 28, 52);
        MainLayoutTable.ColumnCount = 1;
        MainLayoutTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        MainLayoutTable.Controls.Add(HeaderPanel, 0, 0);
        MainLayoutTable.Controls.Add(ApplicationPanel, 0, 1);
        MainLayoutTable.Controls.Add(ComponentsPanel, 0, 2);
        MainLayoutTable.Controls.Add(FooterPanel, 0, 3);
        MainLayoutTable.Dock = DockStyle.Fill;
        MainLayoutTable.Location = new Point(0, 0);
        MainLayoutTable.Margin = new Padding(0);
        MainLayoutTable.Name = "MainLayoutTable";
        MainLayoutTable.RowCount = 4;
        MainLayoutTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 115F));
        MainLayoutTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 145F));
        MainLayoutTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 240F));
        MainLayoutTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 55F));
        MainLayoutTable.Size = new Size(935, 564);
        MainLayoutTable.TabIndex = 0;
        MainLayoutTable.VisualStylesMode = VisualStylesMode.Latest;
        // 
        // HeaderPanel
        // 
        HeaderPanel.Controls.Add(LogoImage);
        HeaderPanel.Controls.Add(ApplicationNameLabel);
        HeaderPanel.Controls.Add(TaglineLabel);
        HeaderPanel.Controls.Add(CloseButton);
        HeaderPanel.Dock = DockStyle.Fill;
        HeaderPanel.GradientEnd = Color.FromArgb(8, 28, 52);
        HeaderPanel.GradientStart = Color.FromArgb(23, 58, 96);
        HeaderPanel.Location = new Point(0, 0);
        HeaderPanel.Margin = new Padding(0);
        HeaderPanel.Name = "HeaderPanel";
        HeaderPanel.Size = new Size(935, 115);
        HeaderPanel.TabIndex = 0;
        // 
        // LogoImage
        // 
        LogoImage.BackColor = Color.Transparent;
        LogoImage.Image = Properties.Resources.Primary_Logo_Design;
        LogoImage.Location = new Point(18, 14);
        LogoImage.Name = "LogoImage";
        LogoImage.Size = new Size(92, 92);
        LogoImage.SizeMode = PictureBoxSizeMode.Zoom;
        LogoImage.TabIndex = 0;
        LogoImage.TabStop = false;
        // 
        // ApplicationNameLabel
        // 
        ApplicationNameLabel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        ApplicationNameLabel.AutoEllipsis = true;
        ApplicationNameLabel.BackColor = Color.Transparent;
        ApplicationNameLabel.Font = new Font("Cinzel", 20F, FontStyle.Bold, GraphicsUnit.Point, 0);
        ApplicationNameLabel.ForeColor = Color.White;
        ApplicationNameLabel.Location = new Point(119, 6);
        ApplicationNameLabel.Name = "ApplicationNameLabel";
        ApplicationNameLabel.Size = new Size(781, 48);
        ApplicationNameLabel.TabIndex = 1;
        ApplicationNameLabel.Text = "NetDB Management Studio";
        ApplicationNameLabel.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // TaglineLabel
        // 
        TaglineLabel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        TaglineLabel.BackColor = Color.Transparent;
        TaglineLabel.Font = new Font("Segoe UI", 10F);
        TaglineLabel.ForeColor = Color.FromArgb(220, 232, 245);
        TaglineLabel.Location = new Point(119, 58);
        TaglineLabel.Name = "TaglineLabel";
        TaglineLabel.Size = new Size(793, 50);
        TaglineLabel.TabIndex = 2;
        TaglineLabel.Text = "The code library provides an engine for a local in-memory RDBMS and query workspace.  This provides the management application for interacting with these database files.";
        // 
        // CloseButton
        // 
        CloseButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        CloseButton.BackColor = Color.Transparent;
        CloseButton.FlatStyle = FlatStyle.Flat;
        CloseButton.Font = new Font("Segoe UI", 11F);
        CloseButton.ForeColor = Color.White;
        CloseButton.Location = new Point(905, 0);
        CloseButton.Name = "CloseButton";
        CloseButton.Size = new Size(30, 30);
        CloseButton.TabIndex = 3;
        CloseButton.TabStop = false;
        CloseButton.Text = "✕";
        CloseButton.UseVisualStyleBackColor = false;
        // 
        // ApplicationPanel
        // 
        ApplicationPanel.BackColor = Color.Transparent;
        ApplicationPanel.Controls.Add(VersionHeaderLabel);
        ApplicationPanel.Controls.Add(ApplicationInfoLayout);
        ApplicationPanel.Dock = DockStyle.Fill;
        ApplicationPanel.Location = new Point(0, 115);
        ApplicationPanel.Margin = new Padding(0);
        ApplicationPanel.Name = "ApplicationPanel";
        ApplicationPanel.Size = new Size(935, 145);
        ApplicationPanel.TabIndex = 1;
        // 
        // VersionHeaderLabel
        // 
        VersionHeaderLabel.BackColor = Color.Transparent;
        VersionHeaderLabel.Dock = DockStyle.Top;
        VersionHeaderLabel.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        VersionHeaderLabel.ForeColor = Color.White;
        VersionHeaderLabel.Location = new Point(0, 0);
        VersionHeaderLabel.Name = "VersionHeaderLabel";
        VersionHeaderLabel.Padding = new Padding(15, 8, 0, 0);
        VersionHeaderLabel.Size = new Size(935, 38);
        VersionHeaderLabel.TabIndex = 0;
        VersionHeaderLabel.Text = "Application information";
        // 
        // ApplicationInfoLayout
        // 
        ApplicationInfoLayout.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        ApplicationInfoLayout.BackColor = Color.FromArgb(14, 39, 67);
        ApplicationInfoLayout.ColumnCount = 4;
        ApplicationInfoLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 17F));
        ApplicationInfoLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33F));
        ApplicationInfoLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 17F));
        ApplicationInfoLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33F));
        ApplicationInfoLayout.Controls.Add(ApplicationCaptionLabel, 0, 0);
        ApplicationInfoLayout.Controls.Add(ApplicationValueLabel, 1, 0);
        ApplicationInfoLayout.Controls.Add(VersionCaptionLabel, 2, 0);
        ApplicationInfoLayout.Controls.Add(VersionValueLabel, 3, 0);
        ApplicationInfoLayout.Controls.Add(EditionCaptionLabel, 0, 1);
        ApplicationInfoLayout.Controls.Add(EditionValueLabel, 1, 1);
        ApplicationInfoLayout.Controls.Add(ReleaseCaptionLabel, 2, 1);
        ApplicationInfoLayout.Controls.Add(ReleaseValueLabel, 3, 1);
        ApplicationInfoLayout.Controls.Add(ArchitectureCaptionLabel, 0, 2);
        ApplicationInfoLayout.Controls.Add(ArchitectureValueLabel, 1, 2);
        ApplicationInfoLayout.Controls.Add(FrameworkCaptionLabel, 2, 2);
        ApplicationInfoLayout.Controls.Add(FrameworkValueLabel, 3, 2);
        ApplicationInfoLayout.Location = new Point(20, 42);
        ApplicationInfoLayout.Name = "ApplicationInfoLayout";
        ApplicationInfoLayout.Padding = new Padding(8, 4, 8, 4);
        ApplicationInfoLayout.RowCount = 3;
        ApplicationInfoLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 33.333F));
        ApplicationInfoLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 33.333F));
        ApplicationInfoLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 33.334F));
        ApplicationInfoLayout.Size = new Size(891, 102);
        ApplicationInfoLayout.TabIndex = 0;
        // 
        // ApplicationCaptionLabel
        // 
        ApplicationCaptionLabel.Dock = DockStyle.Fill;
        ApplicationCaptionLabel.ForeColor = Color.FromArgb(180, 202, 224);
        ApplicationCaptionLabel.Location = new Point(11, 4);
        ApplicationCaptionLabel.Name = "ApplicationCaptionLabel";
        ApplicationCaptionLabel.Size = new Size(212, 31);
        ApplicationCaptionLabel.TabIndex = 0;
        ApplicationCaptionLabel.Text = "Application";
        ApplicationCaptionLabel.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // ApplicationValueLabel
        // 
        ApplicationValueLabel.Dock = DockStyle.Fill;
        ApplicationValueLabel.ForeColor = Color.White;
        ApplicationValueLabel.Location = new Point(229, 4);
        ApplicationValueLabel.Name = "ApplicationValueLabel";
        ApplicationValueLabel.Size = new Size(212, 31);
        ApplicationValueLabel.TabIndex = 0;
        ApplicationValueLabel.Text = "NetDB Management Studio";
        ApplicationValueLabel.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // VersionCaptionLabel
        // 
        VersionCaptionLabel.Dock = DockStyle.Fill;
        VersionCaptionLabel.ForeColor = Color.FromArgb(180, 202, 224);
        VersionCaptionLabel.Location = new Point(447, 4);
        VersionCaptionLabel.Name = "VersionCaptionLabel";
        VersionCaptionLabel.Size = new Size(212, 31);
        VersionCaptionLabel.TabIndex = 0;
        VersionCaptionLabel.Text = "Version";
        VersionCaptionLabel.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // VersionValueLabel
        // 
        VersionValueLabel.Dock = DockStyle.Fill;
        VersionValueLabel.ForeColor = Color.White;
        VersionValueLabel.Location = new Point(665, 4);
        VersionValueLabel.Name = "VersionValueLabel";
        VersionValueLabel.Size = new Size(215, 31);
        VersionValueLabel.TabIndex = 0;
        VersionValueLabel.Text = "11.98.1.0";
        VersionValueLabel.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // EditionCaptionLabel
        // 
        EditionCaptionLabel.Dock = DockStyle.Fill;
        EditionCaptionLabel.ForeColor = Color.FromArgb(180, 202, 224);
        EditionCaptionLabel.Location = new Point(11, 35);
        EditionCaptionLabel.Name = "EditionCaptionLabel";
        EditionCaptionLabel.Size = new Size(212, 31);
        EditionCaptionLabel.TabIndex = 0;
        EditionCaptionLabel.Text = "Edition";
        EditionCaptionLabel.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // EditionValueLabel
        // 
        EditionValueLabel.Dock = DockStyle.Fill;
        EditionValueLabel.ForeColor = Color.White;
        EditionValueLabel.Location = new Point(229, 35);
        EditionValueLabel.Name = "EditionValueLabel";
        EditionValueLabel.Size = new Size(212, 31);
        EditionValueLabel.TabIndex = 0;
        EditionValueLabel.Text = "Management Studio";
        EditionValueLabel.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // ReleaseCaptionLabel
        // 
        ReleaseCaptionLabel.Dock = DockStyle.Fill;
        ReleaseCaptionLabel.ForeColor = Color.FromArgb(180, 202, 224);
        ReleaseCaptionLabel.Location = new Point(447, 35);
        ReleaseCaptionLabel.Name = "ReleaseCaptionLabel";
        ReleaseCaptionLabel.Size = new Size(212, 31);
        ReleaseCaptionLabel.TabIndex = 0;
        ReleaseCaptionLabel.Text = "Build";
        ReleaseCaptionLabel.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // ReleaseValueLabel
        // 
        ReleaseValueLabel.Dock = DockStyle.Fill;
        ReleaseValueLabel.ForeColor = Color.White;
        ReleaseValueLabel.Location = new Point(665, 35);
        ReleaseValueLabel.Name = "ReleaseValueLabel";
        ReleaseValueLabel.Size = new Size(215, 31);
        ReleaseValueLabel.TabIndex = 0;
        ReleaseValueLabel.Text = "Desktop";
        ReleaseValueLabel.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // ArchitectureCaptionLabel
        // 
        ArchitectureCaptionLabel.Dock = DockStyle.Fill;
        ArchitectureCaptionLabel.ForeColor = Color.FromArgb(180, 202, 224);
        ArchitectureCaptionLabel.Location = new Point(11, 66);
        ArchitectureCaptionLabel.Name = "ArchitectureCaptionLabel";
        ArchitectureCaptionLabel.Size = new Size(212, 32);
        ArchitectureCaptionLabel.TabIndex = 0;
        ArchitectureCaptionLabel.Text = "Architecture";
        ArchitectureCaptionLabel.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // ArchitectureValueLabel
        // 
        ArchitectureValueLabel.Dock = DockStyle.Fill;
        ArchitectureValueLabel.ForeColor = Color.White;
        ArchitectureValueLabel.Location = new Point(229, 66);
        ArchitectureValueLabel.Name = "ArchitectureValueLabel";
        ArchitectureValueLabel.Size = new Size(212, 32);
        ArchitectureValueLabel.TabIndex = 0;
        ArchitectureValueLabel.Text = "64-bit";
        ArchitectureValueLabel.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // FrameworkCaptionLabel
        // 
        FrameworkCaptionLabel.Dock = DockStyle.Fill;
        FrameworkCaptionLabel.ForeColor = Color.FromArgb(180, 202, 224);
        FrameworkCaptionLabel.Location = new Point(447, 66);
        FrameworkCaptionLabel.Name = "FrameworkCaptionLabel";
        FrameworkCaptionLabel.Size = new Size(212, 32);
        FrameworkCaptionLabel.TabIndex = 0;
        FrameworkCaptionLabel.Text = "Runtime";
        FrameworkCaptionLabel.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // FrameworkValueLabel
        // 
        FrameworkValueLabel.Dock = DockStyle.Fill;
        FrameworkValueLabel.ForeColor = Color.White;
        FrameworkValueLabel.Location = new Point(665, 66);
        FrameworkValueLabel.Name = "FrameworkValueLabel";
        FrameworkValueLabel.Size = new Size(215, 32);
        FrameworkValueLabel.TabIndex = 0;
        FrameworkValueLabel.Text = "11.0.1";
        FrameworkValueLabel.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // ComponentsPanel
        // 
        ComponentsPanel.BackColor = Color.FromArgb(8, 28, 52);
        ComponentsPanel.Controls.Add(ComponentsGrid);
        ComponentsPanel.Controls.Add(ComponentsLabel);
        ComponentsPanel.Dock = DockStyle.Fill;
        ComponentsPanel.Location = new Point(0, 260);
        ComponentsPanel.Margin = new Padding(0);
        ComponentsPanel.Name = "ComponentsPanel";
        ComponentsPanel.Padding = new Padding(24, 8, 24, 12);
        ComponentsPanel.Size = new Size(935, 240);
        ComponentsPanel.TabIndex = 2;
        // 
        // ComponentsGrid
        // 
        ComponentsGrid.AllowUserToAddRows = false;
        ComponentsGrid.AllowUserToDeleteRows = false;
        ComponentsGrid.AutoGenerateColumns = false;
        ComponentsGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        ComponentsGrid.BackgroundColor = Color.FromArgb(14, 39, 67);
        ComponentsGrid.BorderStyle = BorderStyle.None;
        dataGridViewCellStyle3.Alignment = DataGridViewContentAlignment.MiddleLeft;
        dataGridViewCellStyle3.BackColor = Color.FromArgb(23, 58, 96);
        dataGridViewCellStyle3.Font = new Font("Segoe UI", 9.75F, FontStyle.Bold);
        dataGridViewCellStyle3.ForeColor = Color.White;
        dataGridViewCellStyle3.SelectionBackColor = SystemColors.Highlight;
        dataGridViewCellStyle3.SelectionForeColor = SystemColors.HighlightText;
        dataGridViewCellStyle3.WrapMode = DataGridViewTriState.True;
        ComponentsGrid.ColumnHeadersDefaultCellStyle = dataGridViewCellStyle3;
        ComponentsGrid.Columns.AddRange(new DataGridViewColumn[] { nameDataGridViewTextBoxColumn, versionDataGridViewTextBoxColumn });
        ComponentsGrid.DataSource = componentInfoBindingSource;
        dataGridViewCellStyle4.Alignment = DataGridViewContentAlignment.MiddleLeft;
        dataGridViewCellStyle4.BackColor = Color.FromArgb(14, 39, 67);
        dataGridViewCellStyle4.Font = new Font("Segoe UI", 9.75F);
        dataGridViewCellStyle4.ForeColor = Color.White;
        dataGridViewCellStyle4.SelectionBackColor = Color.FromArgb(38, 84, 128);
        dataGridViewCellStyle4.SelectionForeColor = Color.White;
        dataGridViewCellStyle4.Padding = new Padding(6, 2, 6, 2);
        dataGridViewCellStyle4.WrapMode = DataGridViewTriState.False;
        ComponentsGrid.DefaultCellStyle = dataGridViewCellStyle4;
        ComponentsGrid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
        ComponentsGrid.Dock = DockStyle.Fill;
        ComponentsGrid.EnableHeadersVisualStyles = false;
        ComponentsGrid.GridColor = Color.FromArgb(39, 66, 94);
        ComponentsGrid.Location = new Point(24, 42);
        ComponentsGrid.Name = "ComponentsGrid";
        ComponentsGrid.ReadOnly = true;
        ComponentsGrid.RowHeadersVisible = false;
        ComponentsGrid.Size = new Size(887, 186);
        ComponentsGrid.TabIndex = 0;
        // 
        // nameDataGridViewTextBoxColumn
        // 
        nameDataGridViewTextBoxColumn.DataPropertyName = "Name";
        nameDataGridViewTextBoxColumn.HeaderText = "Name";
        nameDataGridViewTextBoxColumn.Name = "nameDataGridViewTextBoxColumn";
        nameDataGridViewTextBoxColumn.ReadOnly = true;
        // 
        // versionDataGridViewTextBoxColumn
        // 
        versionDataGridViewTextBoxColumn.DataPropertyName = "Version";
        versionDataGridViewTextBoxColumn.HeaderText = "Version";
        versionDataGridViewTextBoxColumn.Name = "versionDataGridViewTextBoxColumn";
        versionDataGridViewTextBoxColumn.ReadOnly = true;
        // 
        // componentInfoBindingSource
        // 
        componentInfoBindingSource.DataSource = typeof(ComponentInfo);
        // 
        // ComponentsLabel
        // 
        ComponentsLabel.BackColor = Color.Transparent;
        ComponentsLabel.Dock = DockStyle.Top;
        ComponentsLabel.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        ComponentsLabel.ForeColor = Color.White;
        ComponentsLabel.Location = new Point(24, 8);
        ComponentsLabel.Name = "ComponentsLabel";
        ComponentsLabel.Size = new Size(887, 34);
        ComponentsLabel.TabIndex = 0;
        ComponentsLabel.Text = "Included components";
        ComponentsLabel.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // FooterPanel
        // 
        FooterPanel.BackColor = Color.FromArgb(8, 28, 52);
        FooterPanel.Controls.Add(CopyrightLabel);
        FooterPanel.Controls.Add(LicenseLink);
        FooterPanel.Controls.Add(CopyInfoButton);
        FooterPanel.Controls.Add(OkButton);
        FooterPanel.Dock = DockStyle.Fill;
        FooterPanel.Location = new Point(0, 500);
        FooterPanel.Margin = new Padding(0);
        FooterPanel.Name = "FooterPanel";
        FooterPanel.Padding = new Padding(24, 8, 24, 8);
        FooterPanel.Size = new Size(935, 64);
        FooterPanel.TabIndex = 3;
        // 
        // CopyrightLabel
        // 
        CopyrightLabel.ForeColor = Color.FromArgb(220, 232, 245);
        CopyrightLabel.Location = new Point(24, 10);
        CopyrightLabel.Name = "CopyrightLabel";
        CopyrightLabel.Size = new Size(420, 22);
        CopyrightLabel.TabIndex = 0;
        CopyrightLabel.Text = "NetDB Management Studio";
        // 
        // LicenseLink
        // 
        LicenseLink.ActiveLinkColor = Color.LightBlue;
        LicenseLink.LinkColor = Color.FromArgb(135, 195, 245);
        LicenseLink.Location = new Point(24, 30);
        LicenseLink.Name = "LicenseLink";
        LicenseLink.Size = new Size(220, 22);
        LicenseLink.TabIndex = 0;
        LicenseLink.TabStop = true;
        LicenseLink.Text = "Third-party component information";
        // 
        // CopyInfoButton
        // 
        CopyInfoButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        CopyInfoButton.Location = new Point(661, 15);
        CopyInfoButton.Name = "CopyInfoButton";
        CopyInfoButton.Size = new Size(135, 32);
        CopyInfoButton.TabIndex = 0;
        CopyInfoButton.Text = "Copy information";
        CopyInfoButton.UseVisualStyleBackColor = true;
        // 
        // OkButton
        // 
        OkButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        OkButton.DialogResult = DialogResult.OK;
        OkButton.Location = new Point(802, 15);
        OkButton.Name = "OkButton";
        OkButton.Size = new Size(109, 32);
        OkButton.TabIndex = 1;
        OkButton.Text = "OK";
        OkButton.UseVisualStyleBackColor = true;
        // 
        // AboutDialog
        // 
        AcceptButton = OkButton;
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        BackColor = Color.FromArgb(8, 28, 52);
        CancelButton = OkButton;
        ClientSize = new Size(935, 564);
        ControlBox = false;
        Controls.Add(MainLayoutTable);
        Font = new Font("Segoe UI", 9F);
        FormBorderStyle = FormBorderStyle.None;
        FormRevealMode = FormRevealMode.Deferred;
        KeyPreview = true;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "AboutDialog";
        StartPosition = FormStartPosition.CenterParent;
        Text = "About NetDB Management Studio";
        VisualStylesMode = VisualStylesMode.Latest;
        MainLayoutTable.ResumeLayout(false);
        HeaderPanel.ResumeLayout(false);
        ((ISupportInitialize)LogoImage).EndInit();
        ApplicationPanel.ResumeLayout(false);
        ApplicationInfoLayout.ResumeLayout(false);
        ComponentsPanel.ResumeLayout(false);
        ((ISupportInitialize)ComponentsGrid).EndInit();
        ((ISupportInitialize)componentInfoBindingSource).EndInit();
        FooterPanel.ResumeLayout(false);
        ResumeLayout(false);
    }
    #endregion

    private TableLayoutPanel MainLayoutTable;
    private GlassPanel HeaderPanel;
    private PictureBox LogoImage;
    private Label ApplicationNameLabel;
    private Label TaglineLabel;
    private Button CloseButton;
    private Panel ApplicationPanel;
    private Label VersionHeaderLabel;
    private TableLayoutPanel ApplicationInfoLayout;
    private Label ApplicationCaptionLabel;
    private Label ApplicationValueLabel;
    private Label VersionCaptionLabel;
    private Label VersionValueLabel;
    private Label EditionCaptionLabel;
    private Label EditionValueLabel;
    private Label ReleaseCaptionLabel;
    private Label ReleaseValueLabel;
    private Label ArchitectureCaptionLabel;
    private Label ArchitectureValueLabel;
    private Label FrameworkCaptionLabel;
    private Label FrameworkValueLabel;
    private Panel ComponentsPanel;
    private Label ComponentsLabel;
    private DataGridView ComponentsGrid;
    private Panel FooterPanel;
    private Label CopyrightLabel;
    private LinkLabel LicenseLink;
    private Button CopyInfoButton;
    private Button OkButton;
    private DataGridViewTextBoxColumn nameDataGridViewTextBoxColumn;
    private DataGridViewTextBoxColumn versionDataGridViewTextBoxColumn;
    private BindingSource componentInfoBindingSource;
}