namespace NetDb.Management.Studio.MainUI;
partial class MainDialog
{
    private System.ComponentModel.IContainer components;
    private void InitializeComponent()
    {
        System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(MainDialog));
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
        DatabaseMenuNewTable = new ToolStripMenuItem();
        DatabaseMenuDesignTable = new ToolStripMenuItem();
        DatabaseMenuEditRows = new ToolStripMenuItem();
        DatabaseMenuCreateTableScript = new ToolStripMenuItem();
        DatabaseMenuTableDiv = new ToolStripSeparator();
        DatabaseMenuRefreshExplorer = new ToolStripMenuItem();
        DatabaseMenuOpsDiv = new ToolStripSeparator();
        DatabaseMenuLastCheckpointError = new ToolStripMenuItem();
        DatabaseMenuBackup = new ToolStripMenuItem();
        ViewMenu = new ToolStripMenuItem();
        ViewMenuObjectExplorer = new ToolStripMenuItem();
        ViewMenuObjectExplorerDetails = new ToolStripMenuItem();
        ViewMenuDiv = new ToolStripSeparator();
        ViewMenuErrorList = new ToolStripMenuItem();
        ViewMenuOutput = new ToolStripMenuItem();
        WindowMenu = new ToolStripMenuItem();
        WindowMenuCascade = new ToolStripMenuItem();
        WindowMenuTileHorizontal = new ToolStripMenuItem();
        WindowMenuTileVertical = new ToolStripMenuItem();
        WindowMenuDiv = new ToolStripSeparator();
        WindowMenuCloseAll = new ToolStripMenuItem();
        HelpMenu = new ToolStripMenuItem();
        HelpMenuSqlReference = new ToolStripMenuItem();
        HelpMenuAbout = new ToolStripMenuItem();
        HelpMenuDiv = new ToolStripSeparator();
        HelpMenuProvidentFoundations = new ToolStripMenuItem();
        MainToolbar = new ToolStrip();
        CreateNewDbButton = new ToolStripButton();
        OpenDbButton = new ToolStripButton();
        CheckpointButton = new ToolStripButton();
        ReloadDbButton = new ToolStripButton();
        ToolDbDiv = new ToolStripSeparator();
        NewQueryButton = new ToolStripButton();
        ToolQueryDiv = new ToolStripSeparator();
        ExecuteButton = new ToolStripButton();
        ToolExecuteDiv = new ToolStripSeparator();
        ParseButton = new ToolStripButton();
        ToolStripParseDivider = new ToolStripSeparator();
        SaveButton = new ToolStripButton();
        SaveAllButton = new ToolStripButton();
        ToolLastDiv = new ToolStripSeparator();
        MainStatus = new StatusStrip();
        MainStatusLabel = new ToolStripStatusLabel();
        ExplorerPanel = new Panel();
        ObjectExplorer = new NetDb.Management.Studio.Controls.ObjectExplorerControl();
        ExplorerSplitter = new Splitter();
        DatabaseMenuImpExpDivider = new ToolStripSeparator();
        DatabaseMenuImport = new ToolStripMenuItem();
        DatabaseMenuExport = new ToolStripMenuItem();
        MainMenu.SuspendLayout();
        MainToolbar.SuspendLayout();
        MainStatus.SuspendLayout();
        ExplorerPanel.SuspendLayout();
        SuspendLayout();
        // 
        // MainMenu
        // 
        MainMenu.Items.AddRange(new ToolStripItem[] { FileMenu, ViewMenu, DatabaseMenu, WindowMenu, HelpMenu });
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
        DatabaseMenu.DropDownItems.AddRange(new ToolStripItem[] { DatabaseMenuNewTable, DatabaseMenuDesignTable, DatabaseMenuEditRows, DatabaseMenuCreateTableScript, DatabaseMenuTableDiv, DatabaseMenuRefreshExplorer, DatabaseMenuOpsDiv, DatabaseMenuLastCheckpointError, DatabaseMenuBackup, DatabaseMenuImpExpDivider, DatabaseMenuImport, DatabaseMenuExport });
        DatabaseMenu.Name = "DatabaseMenu";
        DatabaseMenu.Size = new Size(67, 20);
        DatabaseMenu.Text = "&Database";
        DatabaseMenu.Visible = false;
        // 
        // DatabaseMenuNewTable
        // 
        DatabaseMenuNewTable.Name = "DatabaseMenuNewTable";
        DatabaseMenuNewTable.Size = new Size(187, 22);
        DatabaseMenuNewTable.Text = "&New Table...";
        DatabaseMenuNewTable.ToolTipText = "Designs a new table.";
        // 
        // DatabaseMenuDesignTable
        // 
        DatabaseMenuDesignTable.Name = "DatabaseMenuDesignTable";
        DatabaseMenuDesignTable.Size = new Size(187, 22);
        DatabaseMenuDesignTable.Text = "&Design Table...";
        DatabaseMenuDesignTable.ToolTipText = "Opens the table selected in the Object Explorer in the table designer.";
        // 
        // DatabaseMenuEditRows
        // 
        DatabaseMenuEditRows.Name = "DatabaseMenuEditRows";
        DatabaseMenuEditRows.Size = new Size(187, 22);
        DatabaseMenuEditRows.Text = "&Edit Rows...";
        DatabaseMenuEditRows.ToolTipText = "Opens the rows of the table selected in the Object Explorer in a grid where they can be changed.";
        // 
        // DatabaseMenuCreateTableScript
        // 
        DatabaseMenuCreateTableScript.Name = "DatabaseMenuCreateTableScript";
        DatabaseMenuCreateTableScript.Size = new Size(187, 22);
        DatabaseMenuCreateTableScript.Text = "&New Table Script";
        // 
        // DatabaseMenuTableDiv
        // 
        DatabaseMenuTableDiv.Name = "DatabaseMenuTableDiv";
        DatabaseMenuTableDiv.Size = new Size(184, 6);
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
        ViewMenu.DropDownItems.AddRange(new ToolStripItem[] { ViewMenuObjectExplorer, ViewMenuObjectExplorerDetails, ViewMenuDiv, ViewMenuErrorList, ViewMenuOutput });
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
        // ViewMenuErrorList
        // 
        ViewMenuErrorList.Image = Properties.Resources.ContractError;
        ViewMenuErrorList.Name = "ViewMenuErrorList";
        ViewMenuErrorList.ShortcutKeys = Keys.Control | Keys.E;
        ViewMenuErrorList.Size = new Size(212, 22);
        ViewMenuErrorList.Text = "&Error List";
        ViewMenuErrorList.Visible = false;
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
        WindowMenuCascade.Size = new Size(180, 22);
        WindowMenuCascade.Text = "&Cascade";
        // 
        // WindowMenuTileHorizontal
        // 
        WindowMenuTileHorizontal.Name = "WindowMenuTileHorizontal";
        WindowMenuTileHorizontal.Size = new Size(180, 22);
        WindowMenuTileHorizontal.Text = "&Tile Horizontal";
        // 
        // WindowMenuTileVertical
        // 
        WindowMenuTileVertical.Name = "WindowMenuTileVertical";
        WindowMenuTileVertical.Size = new Size(180, 22);
        WindowMenuTileVertical.Text = "Tile &Vertical";
        // 
        // WindowMenuDiv
        // 
        WindowMenuDiv.Name = "WindowMenuDiv";
        WindowMenuDiv.Size = new Size(177, 6);
        // 
        // WindowMenuCloseAll
        // 
        WindowMenuCloseAll.Enabled = false;
        WindowMenuCloseAll.Image = Properties.Resources.CloseDocumentGroup;
        WindowMenuCloseAll.Name = "WindowMenuCloseAll";
        WindowMenuCloseAll.Size = new Size(180, 22);
        WindowMenuCloseAll.Text = "Close All Windows";
        // 
        // HelpMenu
        // 
        HelpMenu.DropDownItems.AddRange(new ToolStripItem[] { HelpMenuSqlReference, HelpMenuAbout, HelpMenuDiv, HelpMenuProvidentFoundations });
        HelpMenu.Name = "HelpMenu";
        HelpMenu.Size = new Size(44, 20);
        HelpMenu.Text = "&Help";
        // 
        // HelpMenuSqlReference
        // 
        HelpMenuSqlReference.Name = "HelpMenuSqlReference";
        HelpMenuSqlReference.Size = new Size(258, 22);
        HelpMenuSqlReference.Text = "&SQL Reference";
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
        // MainToolbar
        // 
        MainToolbar.GripStyle = ToolStripGripStyle.Hidden;
        MainToolbar.Items.AddRange(new ToolStripItem[] { CreateNewDbButton, OpenDbButton, CheckpointButton, ReloadDbButton, ToolDbDiv, NewQueryButton, ToolQueryDiv, ExecuteButton, ToolExecuteDiv, ParseButton, ToolStripParseDivider, SaveButton, SaveAllButton, ToolLastDiv });
        MainToolbar.Location = new Point(0, 24);
        MainToolbar.Name = "MainToolbar";
        MainToolbar.Padding = new Padding(6, 3, 6, 3);
        MainToolbar.Size = new Size(1200, 33);
        MainToolbar.TabIndex = 3;
        MainToolbar.Text = "toolStrip1";
        // 
        // CreateNewDbButton
        // 
        CreateNewDbButton.DisplayStyle = ToolStripItemDisplayStyle.Image;
        CreateNewDbButton.Image = Properties.Resources.Connect;
        CreateNewDbButton.ImageTransparentColor = Color.Magenta;
        CreateNewDbButton.Name = "CreateNewDbButton";
        CreateNewDbButton.Size = new Size(23, 24);
        CreateNewDbButton.Text = "New Database File";
        CreateNewDbButton.ToolTipText = "Click here to create a new database file.";
        // 
        // OpenDbButton
        // 
        OpenDbButton.DisplayStyle = ToolStripItemDisplayStyle.Image;
        OpenDbButton.Image = Properties.Resources.OnPremisesDatabase;
        OpenDbButton.ImageTransparentColor = Color.Magenta;
        OpenDbButton.Name = "OpenDbButton";
        OpenDbButton.Size = new Size(23, 24);
        OpenDbButton.Text = "Open Database File";
        OpenDbButton.ToolTipText = "Click here to open a database file.";
        // 
        // CheckpointButton
        // 
        CheckpointButton.DisplayStyle = ToolStripItemDisplayStyle.Image;
        CheckpointButton.Image = Properties.Resources.Checkmark;
        CheckpointButton.ImageTransparentColor = Color.Magenta;
        CheckpointButton.Name = "CheckpointButton";
        CheckpointButton.Size = new Size(23, 24);
        CheckpointButton.Text = "Checkpoint";
        CheckpointButton.ToolTipText = "Click here to save the database in memory to disk.";
        // 
        // ReloadDbButton
        // 
        ReloadDbButton.DisplayStyle = ToolStripItemDisplayStyle.Image;
        ReloadDbButton.Image = Properties.Resources.LiveDataSource;
        ReloadDbButton.ImageTransparentColor = Color.Magenta;
        ReloadDbButton.Name = "ReloadDbButton";
        ReloadDbButton.Size = new Size(23, 24);
        ReloadDbButton.Text = "Reload Data";
        ReloadDbButton.ToolTipText = "Click here to reload the data content from disk.";
        // 
        // ToolDbDiv
        // 
        ToolDbDiv.Name = "ToolDbDiv";
        ToolDbDiv.Size = new Size(6, 27);
        // 
        // NewQueryButton
        // 
        NewQueryButton.Image = Properties.Resources.QueryView;
        NewQueryButton.ImageTransparentColor = Color.Magenta;
        NewQueryButton.Name = "NewQueryButton";
        NewQueryButton.Size = new Size(86, 24);
        NewQueryButton.Text = "New Query";
        NewQueryButton.ToolTipText = "Click here to create a new SQL Query window.";
        // 
        // ToolQueryDiv
        // 
        ToolQueryDiv.Name = "ToolQueryDiv";
        ToolQueryDiv.Size = new Size(6, 27);
        // 
        // ExecuteButton
        // 
        ExecuteButton.Image = Properties.Resources.Play;
        ExecuteButton.ImageTransparentColor = Color.Magenta;
        ExecuteButton.Name = "ExecuteButton";
        ExecuteButton.Size = new Size(68, 24);
        ExecuteButton.Text = "Execute";
        ExecuteButton.ToolTipText = "Click here to execute the current SQL Query.";
        // 
        // ToolExecuteDiv
        // 
        ToolExecuteDiv.Name = "ToolExecuteDiv";
        ToolExecuteDiv.Size = new Size(6, 27);
        // 
        // ParseButton
        // 
        ParseButton.DisplayStyle = ToolStripItemDisplayStyle.Image;
        ParseButton.Image = Properties.Resources.Parse;
        ParseButton.ImageScaling = ToolStripItemImageScaling.None;
        ParseButton.ImageTransparentColor = Color.Magenta;
        ParseButton.Name = "ParseButton";
        ParseButton.Size = new Size(23, 24);
        ParseButton.Text = "Parse SQL Query";
        ParseButton.ToolTipText = "Click to parse the SQL Query and check for errors.";
        // 
        // ToolStripParseDivider
        // 
        ToolStripParseDivider.Name = "ToolStripParseDivider";
        ToolStripParseDivider.Size = new Size(6, 27);
        // 
        // SaveButton
        // 
        SaveButton.DisplayStyle = ToolStripItemDisplayStyle.Image;
        SaveButton.Image = Properties.Resources.Save;
        SaveButton.ImageTransparentColor = Color.Magenta;
        SaveButton.Name = "SaveButton";
        SaveButton.Size = new Size(23, 24);
        SaveButton.Text = "Save Query";
        SaveButton.ToolTipText = "Click here to save the current SQL Query.";
        // 
        // SaveAllButton
        // 
        SaveAllButton.DisplayStyle = ToolStripItemDisplayStyle.Image;
        SaveAllButton.Image = Properties.Resources.SaveAll;
        SaveAllButton.ImageTransparentColor = Color.Magenta;
        SaveAllButton.Name = "SaveAllButton";
        SaveAllButton.Size = new Size(23, 24);
        SaveAllButton.Text = "Save All";
        SaveAllButton.ToolTipText = "Click here to save all open SQL Queries.";
        // 
        // ToolLastDiv
        // 
        ToolLastDiv.Name = "ToolLastDiv";
        ToolLastDiv.Size = new Size(6, 27);
        // 
        // MainStatus
        // 
        MainStatus.BackColor = SystemColors.Highlight;
        MainStatus.ForeColor = SystemColors.HighlightText;
        MainStatus.Items.AddRange(new ToolStripItem[] { MainStatusLabel });
        MainStatus.Location = new Point(0, 738);
        MainStatus.Name = "MainStatus";
        MainStatus.Size = new Size(1200, 22);
        MainStatus.TabIndex = 4;
        MainStatus.Text = "statusStrip1";
        // 
        // MainStatusLabel
        // 
        MainStatusLabel.Name = "MainStatusLabel";
        MainStatusLabel.Size = new Size(39, 17);
        MainStatusLabel.Text = "Ready";
        // 
        // ExplorerPanel
        // 
        ExplorerPanel.Controls.Add(ObjectExplorer);
        ExplorerPanel.Dock = DockStyle.Left;
        ExplorerPanel.Location = new Point(0, 57);
        ExplorerPanel.Name = "ExplorerPanel";
        ExplorerPanel.Size = new Size(310, 681);
        ExplorerPanel.TabIndex = 6;
        // 
        // ObjectExplorer
        // 
        ObjectExplorer.Dock = DockStyle.Fill;
        ObjectExplorer.Font = new Font("Segoe UI", 9.75F);
        ObjectExplorer.Location = new Point(0, 0);
        ObjectExplorer.Margin = new Padding(4, 3, 4, 3);
        ObjectExplorer.Name = "ObjectExplorer";
        ObjectExplorer.Size = new Size(310, 681);
        ObjectExplorer.TabIndex = 1;
        // 
        // ExplorerSplitter
        // 
        ExplorerSplitter.Location = new Point(310, 57);
        ExplorerSplitter.Name = "ExplorerSplitter";
        ExplorerSplitter.Size = new Size(5, 681);
        ExplorerSplitter.TabIndex = 7;
        ExplorerSplitter.TabStop = false;
        // 
        // DatabaseMenuImpExpDivider
        // 
        DatabaseMenuImpExpDivider.Name = "DatabaseMenuImpExpDivider";
        DatabaseMenuImpExpDivider.Size = new Size(184, 6);
        // 
        // DatabaseMenuImport
        // 
        DatabaseMenuImport.Name = "DatabaseMenuImport";
        DatabaseMenuImport.Size = new Size(187, 22);
        DatabaseMenuImport.Text = "&Import...";
        // 
        // DatabaseMenuExport
        // 
        DatabaseMenuExport.Name = "DatabaseMenuExport";
        DatabaseMenuExport.Size = new Size(187, 22);
        DatabaseMenuExport.Text = "E&xport...";
        // 
        // MainDialog
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(1200, 760);
        Controls.Add(ExplorerSplitter);
        Controls.Add(ExplorerPanel);
        Controls.Add(MainStatus);
        Controls.Add(MainToolbar);
        Controls.Add(MainMenu);
        FormRevealMode = FormRevealMode.Deferred;
        Icon = (Icon)resources.GetObject("$this.Icon");
        IsMdiContainer = true;
        KeyPreview = true;
        MainMenuStrip = MainMenu;
        MinimumSize = new Size(750, 500);
        Name = "MainDialog";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "Provident Foundations NetDB Management Studio";
        VisualStylesMode = VisualStylesMode.Latest;
        WindowState = FormWindowState.Maximized;
        MainMenu.ResumeLayout(false);
        MainMenu.PerformLayout();
        MainToolbar.ResumeLayout(false);
        MainToolbar.PerformLayout();
        MainStatus.ResumeLayout(false);
        MainStatus.PerformLayout();
        ExplorerPanel.ResumeLayout(false);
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
    private ToolStripMenuItem DatabaseMenuNewTable;
    private ToolStripMenuItem DatabaseMenuDesignTable;
    private ToolStripMenuItem DatabaseMenuEditRows;
    private ToolStripSeparator DatabaseMenuTableDiv;
    private ToolStripMenuItem DatabaseMenuRefreshExplorer;
    private ToolStripSeparator DatabaseMenuOpsDiv;
    private ToolStripMenuItem DatabaseMenuLastCheckpointError;
    private ToolStripMenuItem DatabaseMenuBackup;
    private ToolStripMenuItem ViewMenu;
    private ToolStripMenuItem ViewMenuObjectExplorer;
    private ToolStripMenuItem ViewMenuObjectExplorerDetails;
    private ToolStripSeparator ViewMenuDiv;
    private ToolStripMenuItem ViewMenuErrorList;
    private ToolStripMenuItem ViewMenuOutput;
    private ToolStripMenuItem WindowMenu;
    private ToolStripMenuItem HelpMenu;
    private ToolStripMenuItem WindowMenuCascade;
    private ToolStripMenuItem WindowMenuTileHorizontal;
    private ToolStripMenuItem WindowMenuTileVertical;
    private ToolStripMenuItem HelpMenuSqlReference;
    private ToolStripMenuItem HelpMenuAbout;
    private ToolStripSeparator HelpMenuDiv;
    private ToolStripMenuItem HelpMenuProvidentFoundations;
    private ToolStripSeparator WindowMenuDiv;
    private ToolStripMenuItem WindowMenuCloseAll;
    private ToolStrip MainToolbar;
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
    private Controls.ObjectExplorerControl ObjectExplorer;
    private Splitter ExplorerSplitter;
    private ToolStripStatusLabel MainStatusLabel;
    private ToolStripButton ParseButton;
    private ToolStripSeparator ToolStripParseDivider;
    private ToolStripSeparator DatabaseMenuImpExpDivider;
    private ToolStripMenuItem DatabaseMenuImport;
    private ToolStripMenuItem DatabaseMenuExport;
}
