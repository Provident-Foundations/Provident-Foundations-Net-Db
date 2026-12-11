#nullable enable

namespace NetDb.Management.Studio;

partial class MainDialog
{
    private System.ComponentModel.IContainer? components;

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        MainMenu = new MenuStrip();
        FileMenu = new ToolStripMenuItem();
        FileMenuCreateNewDb = new ToolStripMenuItem();
        FileMenuOpenDb = new ToolStripMenuItem();
        FileMenuCloseDb = new ToolStripMenuItem();
        FileMenuDbDiv = new ToolStripSeparator();
        FileMenuCheckpoint = new ToolStripMenuItem();
        FileMenuReload = new ToolStripMenuItem();
        FileMenuDbIoDiv = new ToolStripSeparator();
        FileMenuNewQuery = new ToolStripMenuItem();
        FileMenuOpenQueryFile = new ToolStripMenuItem();
        FileMenuSaveQuery = new ToolStripMenuItem();
        FileMenuSaveQueryAs = new ToolStripMenuItem();
        FileMenuSaveAll = new ToolStripMenuItem();
        FileMenuQueryIoDiv = new ToolStripSeparator();
        FileMenuExit = new ToolStripMenuItem();
        DatabaseMenu = new ToolStripMenuItem();
        DatabaseMenuCreateTableScript = new ToolStripMenuItem();
        DatabaseMenuRefreshExplorer = new ToolStripMenuItem();
        DatabaseMenuOpsDiv = new ToolStripSeparator();
        DatabaseMenuLastCheckpointError = new ToolStripMenuItem();
        DatabaseMenuBackup = new ToolStripMenuItem();
        ViewMenu = new ToolStripMenuItem();
        ViewMenuObjectExplorer = new ToolStripMenuItem();
        ViewMenuObjectExplorerDetails = new ToolStripMenuItem();
        ViewMenuDiv = new ToolStripSeparator();
        errorListToolStripMenuItem = new ToolStripMenuItem();
        ViewMenuOutput = new ToolStripMenuItem();
        WindowMenu = new ToolStripMenuItem();
        WindowMenuCascade = new ToolStripMenuItem();
        WindowMenuTileHorizontal = new ToolStripMenuItem();
        WindowMenuTileVertical = new ToolStripMenuItem();
        WindowMenuDiv = new ToolStripSeparator();
        WindowMenuCloseAll = new ToolStripMenuItem();
        HelpMenu = new ToolStripMenuItem();
        HelpMenuAbout = new ToolStripMenuItem();
        HelpMenuDiv = new ToolStripSeparator();
        HelpMenuProvidentFoundations = new ToolStripMenuItem();
        toolStrip1 = new ToolStrip();
        CreateNewDbButton = new ToolStripButton();
        OpenDbButton = new ToolStripButton();
        CheckpointButton = new ToolStripButton();
        ReloadDbButton = new ToolStripButton();
        ToolDbDiv = new ToolStripSeparator();
        NewQueryButton = new ToolStripButton();
        ToolQueryDiv = new ToolStripSeparator();
        ExecuteButton = new ToolStripButton();
        ToolExecuteDiv = new ToolStripSeparator();
        SaveButton = new ToolStripButton();
        SaveAllButton = new ToolStripButton();
        ToolLastDiv = new ToolStripSeparator();
        MainStatus = new StatusStrip();
        ExplorerPanel = new Panel();
        DbTree = new TreeView();
        DbTreeMenu = new ContextMenuStrip(components);
        DbMenuNewQuery = new ToolStripMenuItem();
        DbMenuCreateTableScript = new ToolStripMenuItem();
        DbMenuSelectRows = new ToolStripMenuItem();
        DbMenuRefresh = new ToolStripMenuItem();
        ExplorerTitlePanel = new Panel();
        ObjectExplorerLabel = new Label();
        CloseExplorerButton = new Button();
        ExplorerSplitter = new Splitter();
        MainStatusLabel = new ToolStripStatusLabel();
        MainMenu.SuspendLayout();
        toolStrip1.SuspendLayout();
        MainStatus.SuspendLayout();
        ExplorerPanel.SuspendLayout();
        DbTreeMenu.SuspendLayout();
        ExplorerTitlePanel.SuspendLayout();
        SuspendLayout();
        // 
        // MainMenu
        // 
        MainMenu.Items.AddRange(new ToolStripItem[] { FileMenu, DatabaseMenu, ViewMenu, WindowMenu, HelpMenu });
        MainMenu.Location = new Point(0, 0);
        MainMenu.MdiWindowListItem = WindowMenu;
        MainMenu.Name = "MainMenu";
        MainMenu.RenderMode = ToolStripRenderMode.Professional;
        MainMenu.Size = new Size(1200, 24);
        MainMenu.TabIndex = 1;
        MainMenu.VisualStylesMode = VisualStylesMode.Latest;
        // 
        // FileMenu
        // 
        FileMenu.DropDownItems.AddRange(new ToolStripItem[] { FileMenuCreateNewDb, FileMenuOpenDb, FileMenuCloseDb, FileMenuDbDiv, FileMenuCheckpoint, FileMenuReload, FileMenuDbIoDiv, FileMenuNewQuery, FileMenuOpenQueryFile, FileMenuSaveQuery, FileMenuSaveQueryAs, FileMenuSaveAll, FileMenuQueryIoDiv, FileMenuExit });
        FileMenu.Name = "FileMenu";
        FileMenu.Size = new Size(37, 20);
        FileMenu.Text = "&File";
        // 
        // FileMenuCreateNewDb
        // 
        FileMenuCreateNewDb.Image = Properties.Resources.Connect;
        FileMenuCreateNewDb.Name = "FileMenuCreateNewDb";
        FileMenuCreateNewDb.Size = new Size(195, 22);
        FileMenuCreateNewDb.Text = "Create &New Database...";
        // 
        // FileMenuOpenDb
        // 
        FileMenuOpenDb.Image = Properties.Resources.OnPremisesDatabase;
        FileMenuOpenDb.Name = "FileMenuOpenDb";
        FileMenuOpenDb.Size = new Size(195, 22);
        FileMenuOpenDb.Text = "&Open Database...";
        // 
        // FileMenuCloseDb
        // 
        FileMenuCloseDb.Name = "FileMenuCloseDb";
        FileMenuCloseDb.Size = new Size(195, 22);
        FileMenuCloseDb.Text = "Close Database";
        FileMenuCloseDb.Visible = false;
        // 
        // FileMenuDbDiv
        // 
        FileMenuDbDiv.Name = "FileMenuDbDiv";
        FileMenuDbDiv.Size = new Size(192, 6);
        // 
        // FileMenuCheckpoint
        // 
        FileMenuCheckpoint.Image = Properties.Resources.Checkmark;
        FileMenuCheckpoint.Name = "FileMenuCheckpoint";
        FileMenuCheckpoint.Size = new Size(195, 22);
        FileMenuCheckpoint.Text = "&Checkpoint";
        FileMenuCheckpoint.Visible = false;
        // 
        // FileMenuReload
        // 
        FileMenuReload.Image = Properties.Resources.LiveDataSource;
        FileMenuReload.Name = "FileMenuReload";
        FileMenuReload.Size = new Size(195, 22);
        FileMenuReload.Text = "&Reload Database";
        FileMenuReload.Visible = false;
        // 
        // FileMenuDbIoDiv
        // 
        FileMenuDbIoDiv.Name = "FileMenuDbIoDiv";
        FileMenuDbIoDiv.Size = new Size(192, 6);
        FileMenuDbIoDiv.Visible = false;
        // 
        // FileMenuNewQuery
        // 
        FileMenuNewQuery.Image = Properties.Resources.QueryView;
        FileMenuNewQuery.Name = "FileMenuNewQuery";
        FileMenuNewQuery.Size = new Size(195, 22);
        FileMenuNewQuery.Text = "New &Query";
        FileMenuNewQuery.Visible = false;
        // 
        // FileMenuOpenQueryFile
        // 
        FileMenuOpenQueryFile.Name = "FileMenuOpenQueryFile";
        FileMenuOpenQueryFile.Size = new Size(195, 22);
        FileMenuOpenQueryFile.Text = "Open SQ&L File...";
        FileMenuOpenQueryFile.Visible = false;
        // 
        // FileMenuSaveQuery
        // 
        FileMenuSaveQuery.Image = Properties.Resources.Save;
        FileMenuSaveQuery.Name = "FileMenuSaveQuery";
        FileMenuSaveQuery.ShortcutKeys = Keys.Control | Keys.S;
        FileMenuSaveQuery.Size = new Size(195, 22);
        FileMenuSaveQuery.Text = "&Save Query";
        FileMenuSaveQuery.Visible = false;
        // 
        // FileMenuSaveQueryAs
        // 
        FileMenuSaveQueryAs.Name = "FileMenuSaveQueryAs";
        FileMenuSaveQueryAs.Size = new Size(195, 22);
        FileMenuSaveQueryAs.Text = "Save Query &As...";
        FileMenuSaveQueryAs.Visible = false;
        // 
        // FileMenuSaveAll
        // 
        FileMenuSaveAll.Image = Properties.Resources.SaveAll;
        FileMenuSaveAll.Name = "FileMenuSaveAll";
        FileMenuSaveAll.ShortcutKeys = Keys.Control | Keys.Shift | Keys.S;
        FileMenuSaveAll.Size = new Size(195, 22);
        FileMenuSaveAll.Text = "Sa&ve All";
        FileMenuSaveAll.Visible = false;
        // 
        // FileMenuQueryIoDiv
        // 
        FileMenuQueryIoDiv.Name = "FileMenuQueryIoDiv";
        FileMenuQueryIoDiv.Size = new Size(192, 6);
        FileMenuQueryIoDiv.Visible = false;
        // 
        // FileMenuExit
        // 
        FileMenuExit.Image = Properties.Resources.Exit;
        FileMenuExit.Name = "FileMenuExit";
        FileMenuExit.ShortcutKeys = Keys.Alt | Keys.F4;
        FileMenuExit.Size = new Size(195, 22);
        FileMenuExit.Text = "E&xit";
        // 
        // DatabaseMenu
        // 
        DatabaseMenu.DropDownItems.AddRange(new ToolStripItem[] { DatabaseMenuCreateTableScript, DatabaseMenuRefreshExplorer, DatabaseMenuOpsDiv, DatabaseMenuLastCheckpointError, DatabaseMenuBackup });
        DatabaseMenu.Name = "DatabaseMenu";
        DatabaseMenu.Size = new Size(67, 20);
        DatabaseMenu.Text = "&Database";
        DatabaseMenu.Visible = false;
        // 
        // DatabaseMenuCreateTableScript
        // 
        DatabaseMenuCreateTableScript.Name = "DatabaseMenuCreateTableScript";
        DatabaseMenuCreateTableScript.Size = new Size(187, 22);
        DatabaseMenuCreateTableScript.Text = "&Create Table Script...";
        // 
        // DatabaseMenuRefreshExplorer
        // 
        DatabaseMenuRefreshExplorer.Name = "DatabaseMenuRefreshExplorer";
        DatabaseMenuRefreshExplorer.Size = new Size(187, 22);
        DatabaseMenuRefreshExplorer.Text = "&Refresh Explorer";
        // 
        // DatabaseMenuOpsDiv
        // 
        DatabaseMenuOpsDiv.Name = "DatabaseMenuOpsDiv";
        DatabaseMenuOpsDiv.Size = new Size(184, 6);
        // 
        // DatabaseMenuLastCheckpointError
        // 
        DatabaseMenuLastCheckpointError.Name = "DatabaseMenuLastCheckpointError";
        DatabaseMenuLastCheckpointError.Size = new Size(187, 22);
        DatabaseMenuLastCheckpointError.Text = "&Last Checkpoint Error";
        // 
        // DatabaseMenuBackup
        // 
        DatabaseMenuBackup.Name = "DatabaseMenuBackup";
        DatabaseMenuBackup.Size = new Size(187, 22);
        DatabaseMenuBackup.Text = "&Backup...";
        // 
        // ViewMenu
        // 
        ViewMenu.DropDownItems.AddRange(new ToolStripItem[] { ViewMenuObjectExplorer, ViewMenuObjectExplorerDetails, ViewMenuDiv, errorListToolStripMenuItem, ViewMenuOutput });
        ViewMenu.Name = "ViewMenu";
        ViewMenu.Size = new Size(44, 20);
        ViewMenu.Text = "&View";
        // 
        // ViewMenuObjectExplorer
        // 
        ViewMenuObjectExplorer.Image = Properties.Resources.ObjectLifetimeView;
        ViewMenuObjectExplorer.Name = "ViewMenuObjectExplorer";
        ViewMenuObjectExplorer.ShortcutKeys = Keys.F8;
        ViewMenuObjectExplorer.Size = new Size(212, 22);
        ViewMenuObjectExplorer.Text = "&Object Explorer";
        // 
        // ViewMenuObjectExplorerDetails
        // 
        ViewMenuObjectExplorerDetails.Image = Properties.Resources.PropertyShortcut;
        ViewMenuObjectExplorerDetails.Name = "ViewMenuObjectExplorerDetails";
        ViewMenuObjectExplorerDetails.ShortcutKeys = Keys.F7;
        ViewMenuObjectExplorerDetails.Size = new Size(212, 22);
        ViewMenuObjectExplorerDetails.Text = "Object Explorer &Details";
        // 
        // ViewMenuDiv
        // 
        ViewMenuDiv.Name = "ViewMenuDiv";
        ViewMenuDiv.Size = new Size(209, 6);
        ViewMenuDiv.Visible = false;
        // 
        // errorListToolStripMenuItem
        // 
        errorListToolStripMenuItem.Image = Properties.Resources.ContractError;
        errorListToolStripMenuItem.Name = "errorListToolStripMenuItem";
        errorListToolStripMenuItem.ShortcutKeys = Keys.Control | Keys.E;
        errorListToolStripMenuItem.Size = new Size(212, 22);
        errorListToolStripMenuItem.Text = "&Error List";
        errorListToolStripMenuItem.Visible = false;
        // 
        // ViewMenuOutput
        // 
        ViewMenuOutput.Image = Properties.Resources.Output;
        ViewMenuOutput.Name = "ViewMenuOutput";
        ViewMenuOutput.ShortcutKeys = Keys.Control | Keys.Alt | Keys.O;
        ViewMenuOutput.Size = new Size(212, 22);
        ViewMenuOutput.Text = "O&utput";
        ViewMenuOutput.Visible = false;
        // 
        // WindowMenu
        // 
        WindowMenu.DropDownItems.AddRange(new ToolStripItem[] { WindowMenuCascade, WindowMenuTileHorizontal, WindowMenuTileVertical, WindowMenuDiv, WindowMenuCloseAll });
        WindowMenu.Name = "WindowMenu";
        WindowMenu.Size = new Size(63, 20);
        WindowMenu.Text = "&Window";
        // 
        // WindowMenuCascade
        // 
        WindowMenuCascade.Image = Properties.Resources.CascadingDropDown;
        WindowMenuCascade.Name = "WindowMenuCascade";
        WindowMenuCascade.Size = new Size(172, 22);
        WindowMenuCascade.Text = "&Cascade";
        // 
        // WindowMenuTileHorizontal
        // 
        WindowMenuTileHorizontal.Name = "WindowMenuTileHorizontal";
        WindowMenuTileHorizontal.Size = new Size(172, 22);
        WindowMenuTileHorizontal.Text = "&Tile Horizontal";
        // 
        // WindowMenuTileVertical
        // 
        WindowMenuTileVertical.Name = "WindowMenuTileVertical";
        WindowMenuTileVertical.Size = new Size(172, 22);
        WindowMenuTileVertical.Text = "Tile &Vertical";
        // 
        // WindowMenuDiv
        // 
        WindowMenuDiv.Name = "WindowMenuDiv";
        WindowMenuDiv.Size = new Size(169, 6);
        // 
        // WindowMenuCloseAll
        // 
        WindowMenuCloseAll.Enabled = false;
        WindowMenuCloseAll.Image = Properties.Resources.CloseDocumentGroup;
        WindowMenuCloseAll.Name = "WindowMenuCloseAll";
        WindowMenuCloseAll.Size = new Size(172, 22);
        WindowMenuCloseAll.Text = "Close All Windows";
        // 
        // HelpMenu
        // 
        HelpMenu.DropDownItems.AddRange(new ToolStripItem[] { HelpMenuAbout, HelpMenuDiv, HelpMenuProvidentFoundations });
        HelpMenu.Name = "HelpMenu";
        HelpMenu.Size = new Size(44, 20);
        HelpMenu.Text = "&Help";
        // 
        // HelpMenuAbout
        // 
        HelpMenuAbout.Image = Properties.Resources.AboutBox;
        HelpMenuAbout.Name = "HelpMenuAbout";
        HelpMenuAbout.Size = new Size(258, 22);
        HelpMenuAbout.Text = "&About Net DB Management Studio";
        // 
        // HelpMenuDiv
        // 
        HelpMenuDiv.Name = "HelpMenuDiv";
        HelpMenuDiv.Size = new Size(255, 6);
        // 
        // HelpMenuProvidentFoundations
        // 
        HelpMenuProvidentFoundations.Image = Properties.Resources.App_Icon_Source_16_x_16;
        HelpMenuProvidentFoundations.Name = "HelpMenuProvidentFoundations";
        HelpMenuProvidentFoundations.Size = new Size(258, 22);
        HelpMenuProvidentFoundations.Text = "&Provident Foundations";
        // 
        // toolStrip1
        // 
        toolStrip1.Items.AddRange(new ToolStripItem[] { CreateNewDbButton, OpenDbButton, CheckpointButton, ReloadDbButton, ToolDbDiv, NewQueryButton, ToolQueryDiv, ExecuteButton, ToolExecuteDiv, SaveButton, SaveAllButton, ToolLastDiv });
        toolStrip1.Location = new Point(0, 24);
        toolStrip1.Name = "toolStrip1";
        toolStrip1.Size = new Size(1200, 25);
        toolStrip1.TabIndex = 3;
        toolStrip1.Text = "toolStrip1";
        // 
        // CreateNewDbButton
        // 
        CreateNewDbButton.DisplayStyle = ToolStripItemDisplayStyle.Image;
        CreateNewDbButton.Image = Properties.Resources.Connect;
        CreateNewDbButton.ImageTransparentColor = Color.Magenta;
        CreateNewDbButton.Name = "CreateNewDbButton";
        CreateNewDbButton.Size = new Size(23, 22);
        CreateNewDbButton.Text = "toolStripButton1";
        // 
        // OpenDbButton
        // 
        OpenDbButton.DisplayStyle = ToolStripItemDisplayStyle.Image;
        OpenDbButton.Image = Properties.Resources.OnPremisesDatabase;
        OpenDbButton.ImageTransparentColor = Color.Magenta;
        OpenDbButton.Name = "OpenDbButton";
        OpenDbButton.Size = new Size(23, 22);
        OpenDbButton.Text = "toolStripButton2";
        // 
        // CheckpointButton
        // 
        CheckpointButton.DisplayStyle = ToolStripItemDisplayStyle.Image;
        CheckpointButton.Image = Properties.Resources.Checkmark;
        CheckpointButton.ImageTransparentColor = Color.Magenta;
        CheckpointButton.Name = "CheckpointButton";
        CheckpointButton.Size = new Size(23, 22);
        CheckpointButton.Text = "toolStripButton3";
        // 
        // ReloadDbButton
        // 
        ReloadDbButton.DisplayStyle = ToolStripItemDisplayStyle.Image;
        ReloadDbButton.Image = Properties.Resources.LiveDataSource;
        ReloadDbButton.ImageTransparentColor = Color.Magenta;
        ReloadDbButton.Name = "ReloadDbButton";
        ReloadDbButton.Size = new Size(23, 22);
        ReloadDbButton.Text = "toolStripButton4";
        // 
        // ToolDbDiv
        // 
        ToolDbDiv.Name = "ToolDbDiv";
        ToolDbDiv.Size = new Size(6, 25);
        // 
        // NewQueryButton
        // 
        NewQueryButton.Image = Properties.Resources.QueryView;
        NewQueryButton.ImageTransparentColor = Color.Magenta;
        NewQueryButton.Name = "NewQueryButton";
        NewQueryButton.Size = new Size(86, 22);
        NewQueryButton.Text = "New Query";
        // 
        // ToolQueryDiv
        // 
        ToolQueryDiv.Name = "ToolQueryDiv";
        ToolQueryDiv.Size = new Size(6, 25);
        // 
        // ExecuteButton
        // 
        ExecuteButton.Image = Properties.Resources.Play;
        ExecuteButton.ImageTransparentColor = Color.Magenta;
        ExecuteButton.Name = "ExecuteButton";
        ExecuteButton.Size = new Size(68, 22);
        ExecuteButton.Text = "Execute";
        // 
        // ToolExecuteDiv
        // 
        ToolExecuteDiv.Name = "ToolExecuteDiv";
        ToolExecuteDiv.Size = new Size(6, 25);
        // 
        // SaveButton
        // 
        SaveButton.DisplayStyle = ToolStripItemDisplayStyle.Image;
        SaveButton.Image = Properties.Resources.Save;
        SaveButton.ImageTransparentColor = Color.Magenta;
        SaveButton.Name = "SaveButton";
        SaveButton.Size = new Size(23, 22);
        SaveButton.Text = "toolStripButton6";
        // 
        // SaveAllButton
        // 
        SaveAllButton.DisplayStyle = ToolStripItemDisplayStyle.Image;
        SaveAllButton.Image = Properties.Resources.SaveAll;
        SaveAllButton.ImageTransparentColor = Color.Magenta;
        SaveAllButton.Name = "SaveAllButton";
        SaveAllButton.Size = new Size(23, 22);
        SaveAllButton.Text = "toolStripButton7";
        // 
        // ToolLastDiv
        // 
        ToolLastDiv.Name = "ToolLastDiv";
        ToolLastDiv.Size = new Size(6, 25);
        // 
        // MainStatus
        // 
        MainStatus.Items.AddRange(new ToolStripItem[] { MainStatusLabel });
        MainStatus.Location = new Point(0, 738);
        MainStatus.Name = "MainStatus";
        MainStatus.Size = new Size(1200, 22);
        MainStatus.TabIndex = 4;
        MainStatus.Text = "statusStrip1";
        // 
        // ExplorerPanel
        // 
        ExplorerPanel.Controls.Add(DbTree);
        ExplorerPanel.Controls.Add(ExplorerTitlePanel);
        ExplorerPanel.Dock = DockStyle.Left;
        ExplorerPanel.Location = new Point(0, 49);
        ExplorerPanel.Name = "ExplorerPanel";
        ExplorerPanel.Size = new Size(310, 689);
        ExplorerPanel.TabIndex = 6;
        // 
        // DbTree
        // 
        DbTree.ContextMenuStrip = DbTreeMenu;
        DbTree.Dock = DockStyle.Fill;
        DbTree.Location = new Point(0, 20);
        DbTree.Name = "DbTree";
        DbTree.Size = new Size(310, 669);
        DbTree.TabIndex = 1;
        // 
        // DbTreeMenu
        // 
        DbTreeMenu.Items.AddRange(new ToolStripItem[] { DbMenuNewQuery, DbMenuCreateTableScript, DbMenuSelectRows, DbMenuRefresh });
        DbTreeMenu.Name = "DbTreeMenu";
        DbTreeMenu.Size = new Size(172, 92);
        // 
        // DbMenuNewQuery
        // 
        DbMenuNewQuery.Image = Properties.Resources.QueryView;
        DbMenuNewQuery.Name = "DbMenuNewQuery";
        DbMenuNewQuery.Size = new Size(171, 22);
        DbMenuNewQuery.Text = "New Query";
        // 
        // DbMenuCreateTableScript
        // 
        DbMenuCreateTableScript.Image = Properties.Resources.RowGroups;
        DbMenuCreateTableScript.Name = "DbMenuCreateTableScript";
        DbMenuCreateTableScript.Size = new Size(171, 22);
        DbMenuCreateTableScript.Text = "Create Table Script";
        // 
        // DbMenuSelectRows
        // 
        DbMenuSelectRows.Name = "DbMenuSelectRows";
        DbMenuSelectRows.Size = new Size(171, 22);
        DbMenuSelectRows.Text = "Select Rows";
        // 
        // DbMenuRefresh
        // 
        DbMenuRefresh.Image = Properties.Resources.Refresh;
        DbMenuRefresh.Name = "DbMenuRefresh";
        DbMenuRefresh.Size = new Size(171, 22);
        DbMenuRefresh.Text = "Refresh";
        // 
        // ExplorerTitlePanel
        // 
        ExplorerTitlePanel.Controls.Add(ObjectExplorerLabel);
        ExplorerTitlePanel.Controls.Add(CloseExplorerButton);
        ExplorerTitlePanel.Dock = DockStyle.Top;
        ExplorerTitlePanel.Location = new Point(0, 0);
        ExplorerTitlePanel.Name = "ExplorerTitlePanel";
        ExplorerTitlePanel.Size = new Size(310, 20);
        ExplorerTitlePanel.TabIndex = 0;
        // 
        // ObjectExplorerLabel
        // 
        ObjectExplorerLabel.BackColor = SystemColors.ActiveCaption;
        ObjectExplorerLabel.Dock = DockStyle.Fill;
        ObjectExplorerLabel.ForeColor = SystemColors.ActiveCaptionText;
        ObjectExplorerLabel.Location = new Point(0, 0);
        ObjectExplorerLabel.Name = "ObjectExplorerLabel";
        ObjectExplorerLabel.Size = new Size(290, 20);
        ObjectExplorerLabel.TabIndex = 1;
        ObjectExplorerLabel.Text = "   Object Explorer";
        ObjectExplorerLabel.TextAlign = ContentAlignment.MiddleLeft;
        ObjectExplorerLabel.VisualStylesMode = VisualStylesMode.Latest;
        // 
        // CloseExplorerButton
        // 
        CloseExplorerButton.Dock = DockStyle.Right;
        CloseExplorerButton.FlatStyle = FlatStyle.System;
        CloseExplorerButton.Font = new Font("Segoe MDL2 Assets", 5.25F, FontStyle.Bold, GraphicsUnit.Point, 0);
        CloseExplorerButton.Location = new Point(290, 0);
        CloseExplorerButton.Name = "CloseExplorerButton";
        CloseExplorerButton.Size = new Size(20, 20);
        CloseExplorerButton.TabIndex = 0;
        CloseExplorerButton.Text = "";
        CloseExplorerButton.UseVisualStyleBackColor = true;
        // 
        // ExplorerSplitter
        // 
        ExplorerSplitter.Location = new Point(310, 49);
        ExplorerSplitter.Name = "ExplorerSplitter";
        ExplorerSplitter.Size = new Size(5, 689);
        ExplorerSplitter.TabIndex = 7;
        ExplorerSplitter.TabStop = false;
        // 
        // MainStatusLabel
        // 
        MainStatusLabel.Name = "MainStatusLabel";
        MainStatusLabel.Size = new Size(39, 17);
        MainStatusLabel.Text = "Ready";
        // 
        // MainDialog
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(1200, 760);
        Controls.Add(ExplorerSplitter);
        Controls.Add(ExplorerPanel);
        Controls.Add(MainStatus);
        Controls.Add(toolStrip1);
        Controls.Add(MainMenu);
        DoubleBuffered = true;
        FormRevealMode = FormRevealMode.Deferred;
        IsMdiContainer = true;
        MainMenuStrip = MainMenu;
        MinimumSize = new Size(750, 500);
        Name = "MainDialog";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "Provident Foundations NetDB Management Studio";
        VisualStylesMode = VisualStylesMode.Latest;
        WindowState = FormWindowState.Maximized;
        MainMenu.ResumeLayout(false);
        MainMenu.PerformLayout();
        toolStrip1.ResumeLayout(false);
        toolStrip1.PerformLayout();
        MainStatus.ResumeLayout(false);
        MainStatus.PerformLayout();
        ExplorerPanel.ResumeLayout(false);
        DbTreeMenu.ResumeLayout(false);
        ExplorerTitlePanel.ResumeLayout(false);
        ResumeLayout(false);
        PerformLayout();
    }

    private MenuStrip MainMenu;
    private ToolStripMenuItem FileMenu;
    private ToolStripMenuItem FileMenuCreateNewDb;
    private ToolStripMenuItem FileMenuOpenDb;
    private ToolStripMenuItem FileMenuCloseDb;
    private ToolStripSeparator FileMenuDbDiv;
    private ToolStripMenuItem FileMenuCheckpoint;
    private ToolStripMenuItem FileMenuReload;
    private ToolStripSeparator FileMenuDbIoDiv;
    private ToolStripMenuItem FileMenuNewQuery;
    private ToolStripMenuItem FileMenuOpenQueryFile;
    private ToolStripMenuItem FileMenuSaveQuery;
    private ToolStripMenuItem FileMenuSaveQueryAs;
    private ToolStripSeparator FileMenuQueryIoDiv;
    private ToolStripMenuItem FileMenuExit;
    private ToolStripMenuItem FileMenuSaveAll;
    private ToolStripMenuItem DatabaseMenu;
    private ToolStripMenuItem DatabaseMenuCreateTableScript;
    private ToolStripMenuItem DatabaseMenuRefreshExplorer;
    private ToolStripSeparator DatabaseMenuOpsDiv;
    private ToolStripMenuItem DatabaseMenuLastCheckpointError;
    private ToolStripMenuItem DatabaseMenuBackup;
    private ToolStripMenuItem ViewMenu;
    private ToolStripMenuItem ViewMenuObjectExplorer;
    private ToolStripMenuItem ViewMenuObjectExplorerDetails;
    private ToolStripSeparator ViewMenuDiv;
    private ToolStripMenuItem errorListToolStripMenuItem;
    private ToolStripMenuItem ViewMenuOutput;
    private ToolStripMenuItem WindowMenu;
    private ToolStripMenuItem HelpMenu;
    private ToolStripMenuItem WindowMenuCascade;
    private ToolStripMenuItem WindowMenuTileHorizontal;
    private ToolStripMenuItem WindowMenuTileVertical;
    private ToolStripMenuItem HelpMenuAbout;
    private ToolStripSeparator HelpMenuDiv;
    private ToolStripMenuItem HelpMenuProvidentFoundations;
    private ToolStripSeparator WindowMenuDiv;
    private ToolStripMenuItem WindowMenuCloseAll;
    private ToolStrip toolStrip1;
    private ToolStripButton CreateNewDbButton;
    private ToolStripButton OpenDbButton;
    private ToolStripButton CheckpointButton;
    private ToolStripButton ReloadDbButton;
    private ToolStripSeparator ToolDbDiv;
    private ToolStripButton NewQueryButton;
    private ToolStripSeparator ToolQueryDiv;
    private ToolStripButton SaveButton;
    private ToolStripButton SaveAllButton;
    private ToolStripSeparator ToolLastDiv;
    private StatusStrip MainStatus;
    private ToolStripButton ExecuteButton;
    private ToolStripSeparator ToolExecuteDiv;
    private Panel ExplorerPanel;
    private Panel ExplorerTitlePanel;
    private Label ObjectExplorerLabel;
    private Button CloseExplorerButton;
    private Splitter ExplorerSplitter;
    private TreeView DbTree;
    private ContextMenuStrip DbTreeMenu;
    private ToolStripMenuItem DbMenuNewQuery;
    private ToolStripMenuItem DbMenuCreateTableScript;
    private ToolStripMenuItem DbMenuSelectRows;
    private ToolStripMenuItem DbMenuRefresh;
    private ToolStripStatusLabel MainStatusLabel;
}
