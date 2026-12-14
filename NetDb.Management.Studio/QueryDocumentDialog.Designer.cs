namespace NetDb.Management.Studio;

partial class QueryDocumentDialog
{
    private System.ComponentModel.IContainer components;

    #region Windows Form Designer generated code

    /// <summary>
    /// Required method for Designer support - do not modify
    /// the contents of this method with the code editor.
    /// </summary>
    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(QueryDocumentDialog));
        Splitter = new SplitContainer();
        QueryEditor = new NetDb.Management.Studio.Controls.SqlSyntaxEditor();
        QueryEditorMenu = new MenuStrip();
        EditMenu = new ToolStripMenuItem();
        EditMenuFind = new ToolStripMenuItem();
        EditMenuReplace = new ToolStripMenuItem();
        EditMenuClipDiv = new ToolStripSeparator();
        EditMenuCut = new ToolStripMenuItem();
        EditMenuCopy = new ToolStripMenuItem();
        EditMenuPaste = new ToolStripMenuItem();
        EditMenuDelete = new ToolStripMenuItem();
        EditMenuSelectDiv = new ToolStripSeparator();
        EditMenuSelectAll = new ToolStripMenuItem();
        EditMenuInsertDiv = new ToolStripSeparator();
        EditMenuInsertFile = new ToolStripMenuItem();
        QueryMenu = new ToolStripMenuItem();
        QueryMenuExecute = new ToolStripMenuItem();
        QueryMenuCancelStop = new ToolStripMenuItem();
        QueryMenuParse = new ToolStripMenuItem();
        TableMenu = new ToolStripMenuItem();
        TableMenuCreateTableScript = new ToolStripMenuItem();
        TableMenuCreateTableTemplate = new ToolStripMenuItem();
        TableMenuUseTemplate = new ToolStripMenuItem();
        toolStripMenuItem4 = new ToolStripSeparator();
        OutputTabs = new TabControl();
        MessagePage = new TabPage();
        MessagesText = new TextBox();
        Images = new ImageList(components);
        ttp = new ToolTip(components);
        ((System.ComponentModel.ISupportInitialize)Splitter).BeginInit();
        Splitter.Panel1.SuspendLayout();
        Splitter.Panel2.SuspendLayout();
        Splitter.SuspendLayout();
        QueryEditorMenu.SuspendLayout();
        OutputTabs.SuspendLayout();
        MessagePage.SuspendLayout();
        SuspendLayout();
        // 
        // Splitter
        // 
        Splitter.BackColor = SystemColors.ControlDark;
        Splitter.Dock = DockStyle.Fill;
        Splitter.Location = new Point(0, 0);
        Splitter.Name = "Splitter";
        Splitter.Orientation = Orientation.Horizontal;
        // 
        // Splitter.Panel1
        // 
        Splitter.Panel1.Controls.Add(QueryEditor);
        Splitter.Panel1.Controls.Add(QueryEditorMenu);
        // 
        // Splitter.Panel2
        // 
        Splitter.Panel2.Controls.Add(OutputTabs);
        Splitter.Size = new Size(834, 561);
        Splitter.SplitterDistance = 306;
        Splitter.TabIndex = 0;
        // 
        // QueryEditor
        // 
        QueryEditor.AcceptsTab = true;
        QueryEditor.AutoWordSelection = true;
        QueryEditor.BorderStyle = BorderStyle.None;
        QueryEditor.DetectUrls = false;
        QueryEditor.Dock = DockStyle.Fill;
        QueryEditor.EnableAutoDragDrop = true;
        QueryEditor.Font = new Font("Consolas", 11F, FontStyle.Regular, GraphicsUnit.Point, 0);
        QueryEditor.HideSelection = false;
        QueryEditor.Location = new Point(0, 24);
        QueryEditor.Name = "QueryEditor";
        QueryEditor.ShowSelectionMargin = true;
        QueryEditor.Size = new Size(834, 282);
        QueryEditor.TabIndex = 0;
        QueryEditor.Text = "";
        ttp.SetToolTip(QueryEditor, "Enter the SQL Code to execute here.");
        QueryEditor.VisualStylesMode = VisualStylesMode.Latest;
        QueryEditor.WordWrap = false;
        // 
        // QueryEditorMenu
        // 
        QueryEditorMenu.Items.AddRange(new ToolStripItem[] { EditMenu, QueryMenu, TableMenu });
        QueryEditorMenu.Location = new Point(0, 0);
        QueryEditorMenu.Name = "QueryEditorMenu";
        QueryEditorMenu.RenderMode = ToolStripRenderMode.Professional;
        QueryEditorMenu.Size = new Size(834, 24);
        QueryEditorMenu.TabIndex = 1;
        QueryEditorMenu.VisualStylesMode = VisualStylesMode.Latest;
        // 
        // EditMenu
        // 
        EditMenu.DropDownItems.AddRange(new ToolStripItem[] { EditMenuFind, EditMenuReplace, EditMenuClipDiv, EditMenuCut, EditMenuCopy, EditMenuPaste, EditMenuDelete, EditMenuSelectDiv, EditMenuSelectAll, EditMenuInsertDiv, EditMenuInsertFile });
        EditMenu.MergeAction = MergeAction.Insert;
        EditMenu.MergeIndex = 2;
        EditMenu.Name = "EditMenu";
        EditMenu.Size = new Size(39, 20);
        EditMenu.Text = "&Edit";
        // 
        // EditMenuFind
        // 
        EditMenuFind.Image = Properties.Resources.FindSymbol;
        EditMenuFind.Name = "EditMenuFind";
        EditMenuFind.ShortcutKeys = Keys.Control | Keys.F;
        EditMenuFind.Size = new Size(173, 22);
        EditMenuFind.Text = "&Find...";
        // 
        // EditMenuReplace
        // 
        EditMenuReplace.Name = "EditMenuReplace";
        EditMenuReplace.ShortcutKeys = Keys.Control | Keys.R;
        EditMenuReplace.Size = new Size(173, 22);
        EditMenuReplace.Text = "&Replace...";
        // 
        // EditMenuClipDiv
        // 
        EditMenuClipDiv.Name = "EditMenuClipDiv";
        EditMenuClipDiv.Size = new Size(170, 6);
        // 
        // EditMenuCut
        // 
        EditMenuCut.Image = Properties.Resources.Cut;
        EditMenuCut.Name = "EditMenuCut";
        EditMenuCut.ShortcutKeys = Keys.Control | Keys.X;
        EditMenuCut.Size = new Size(173, 22);
        EditMenuCut.Text = "Cu&t";
        // 
        // EditMenuCopy
        // 
        EditMenuCopy.Image = Properties.Resources.Copy;
        EditMenuCopy.Name = "EditMenuCopy";
        EditMenuCopy.ShortcutKeys = Keys.Control | Keys.C;
        EditMenuCopy.Size = new Size(173, 22);
        EditMenuCopy.Text = "&Copy";
        // 
        // EditMenuPaste
        // 
        EditMenuPaste.Image = Properties.Resources.Paste;
        EditMenuPaste.Name = "EditMenuPaste";
        EditMenuPaste.ShortcutKeys = Keys.Control | Keys.V;
        EditMenuPaste.Size = new Size(173, 22);
        EditMenuPaste.Text = "&Paste";
        // 
        // EditMenuDelete
        // 
        EditMenuDelete.Image = Properties.Resources.DeleteClause;
        EditMenuDelete.Name = "EditMenuDelete";
        EditMenuDelete.ShortcutKeys = Keys.Delete;
        EditMenuDelete.Size = new Size(173, 22);
        EditMenuDelete.Text = "&Delete";
        // 
        // EditMenuSelectDiv
        // 
        EditMenuSelectDiv.Name = "EditMenuSelectDiv";
        EditMenuSelectDiv.Size = new Size(170, 6);
        // 
        // EditMenuSelectAll
        // 
        EditMenuSelectAll.Image = Properties.Resources.SelectAll;
        EditMenuSelectAll.Name = "EditMenuSelectAll";
        EditMenuSelectAll.ShortcutKeys = Keys.Control | Keys.A;
        EditMenuSelectAll.Size = new Size(173, 22);
        EditMenuSelectAll.Text = "Select &All";
        // 
        // EditMenuInsertDiv
        // 
        EditMenuInsertDiv.Name = "EditMenuInsertDiv";
        EditMenuInsertDiv.Size = new Size(170, 6);
        // 
        // EditMenuInsertFile
        // 
        EditMenuInsertFile.Name = "EditMenuInsertFile";
        EditMenuInsertFile.Size = new Size(173, 22);
        EditMenuInsertFile.Text = "Insert File As Text...";
        // 
        // QueryMenu
        // 
        QueryMenu.DropDownItems.AddRange(new ToolStripItem[] { QueryMenuExecute, QueryMenuCancelStop, QueryMenuParse });
        QueryMenu.MergeAction = MergeAction.Insert;
        QueryMenu.MergeIndex = 3;
        QueryMenu.Name = "QueryMenu";
        QueryMenu.Size = new Size(51, 20);
        QueryMenu.Text = "&Query";
        // 
        // QueryMenuExecute
        // 
        QueryMenuExecute.Image = Properties.Resources.Play;
        QueryMenuExecute.Name = "QueryMenuExecute";
        QueryMenuExecute.ShortcutKeys = Keys.Alt | Keys.X;
        QueryMenuExecute.Size = new Size(217, 22);
        QueryMenuExecute.Text = "E&xecute";
        // 
        // QueryMenuCancelStop
        // 
        QueryMenuCancelStop.Enabled = false;
        QueryMenuCancelStop.Image = Properties.Resources.Stop16;
        QueryMenuCancelStop.Name = "QueryMenuCancelStop";
        QueryMenuCancelStop.ShortcutKeys = Keys.Alt | Keys.B;
        QueryMenuCancelStop.Size = new Size(217, 22);
        QueryMenuCancelStop.Text = "&Cancel / Stop Query";
        // 
        // QueryMenuParse
        // 
        QueryMenuParse.Image = Properties.Resources.Parse;
        QueryMenuParse.Name = "QueryMenuParse";
        QueryMenuParse.ShortcutKeys = Keys.Control | Keys.F5;
        QueryMenuParse.Size = new Size(217, 22);
        QueryMenuParse.Text = "&Parse";
        // 
        // TableMenu
        // 
        TableMenu.DropDownItems.AddRange(new ToolStripItem[] { TableMenuCreateTableScript, TableMenuCreateTableTemplate, TableMenuUseTemplate, toolStripMenuItem4 });
        TableMenu.MergeAction = MergeAction.Insert;
        TableMenu.MergeIndex = 4;
        TableMenu.Name = "TableMenu";
        TableMenu.Size = new Size(46, 20);
        TableMenu.Text = "&Table";
        // 
        // TableMenuCreateTableScript
        // 
        TableMenuCreateTableScript.Image = Properties.Resources.Add;
        TableMenuCreateTableScript.Name = "TableMenuCreateTableScript";
        TableMenuCreateTableScript.Size = new Size(262, 22);
        TableMenuCreateTableScript.Text = "Create Table Script...";
        // 
        // TableMenuCreateTableTemplate
        // 
        TableMenuCreateTableTemplate.Image = Properties.Resources.AddSnippet;
        TableMenuCreateTableTemplate.Name = "TableMenuCreateTableTemplate";
        TableMenuCreateTableTemplate.Size = new Size(262, 22);
        TableMenuCreateTableTemplate.Text = "Create New Create Table Template...";
        // 
        // TableMenuUseTemplate
        // 
        TableMenuUseTemplate.Name = "TableMenuUseTemplate";
        TableMenuUseTemplate.Size = new Size(262, 22);
        TableMenuUseTemplate.Text = "&Use Template...";
        // 
        // toolStripMenuItem4
        // 
        toolStripMenuItem4.Name = "toolStripMenuItem4";
        toolStripMenuItem4.Size = new Size(259, 6);
        // 
        // OutputTabs
        // 
        OutputTabs.Controls.Add(MessagePage);
        OutputTabs.Dock = DockStyle.Fill;
        OutputTabs.ImageList = Images;
        OutputTabs.Location = new Point(0, 0);
        OutputTabs.Name = "OutputTabs";
        OutputTabs.Padding = new Point(12, 5);
        OutputTabs.SelectedIndex = 0;
        OutputTabs.Size = new Size(834, 251);
        OutputTabs.TabIndex = 0;
        OutputTabs.VisualStylesMode = VisualStylesMode.Latest;
        // 
        // MessagePage
        // 
        MessagePage.Controls.Add(MessagesText);
        MessagePage.ImageIndex = 0;
        MessagePage.Location = new Point(4, 30);
        MessagePage.Name = "MessagePage";
        MessagePage.Size = new Size(826, 217);
        MessagePage.TabIndex = 0;
        MessagePage.Text = "Messages";
        MessagePage.ToolTipText = "Operation, Status or Error messges.";
        // 
        // MessagesText
        // 
        MessagesText.BackColor = SystemColors.Window;
        MessagesText.BorderStyle = BorderStyle.None;
        MessagesText.Dock = DockStyle.Fill;
        MessagesText.Font = new Font("Consolas", 10F, FontStyle.Regular, GraphicsUnit.Point, 0);
        MessagesText.ForeColor = SystemColors.WindowText;
        MessagesText.Location = new Point(0, 0);
        MessagesText.Multiline = true;
        MessagesText.Name = "MessagesText";
        MessagesText.ReadOnly = true;
        MessagesText.ScrollBars = ScrollBars.Both;
        MessagesText.Size = new Size(826, 217);
        MessagesText.TabIndex = 0;
        MessagesText.VisualStylesMode = VisualStylesMode.Latest;
        MessagesText.WordWrap = false;
        // 
        // Images
        // 
        Images.ColorDepth = ColorDepth.Depth32Bit;
        Images.ImageStream = (ImageListStreamer)resources.GetObject("Images.ImageStream");
        Images.TransparentColor = Color.Transparent;
        Images.Images.SetKeyName(0, "Message.png");
        Images.Images.SetKeyName(1, "ResultsToGrid.png");
        // 
        // QueryDocumentDialog
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        BackColor = SystemColors.Control;
        ClientSize = new Size(834, 561);
        Controls.Add(Splitter);
        FormRevealMode = FormRevealMode.Deferred;
        Icon = (Icon)resources.GetObject("$this.Icon");
        KeyPreview = true;
        MainMenuStrip = QueryEditorMenu;
        Name = "QueryDocumentDialog";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterScreen;
        Text = "Query Editor";
        VisualStylesMode = VisualStylesMode.Latest;
        WindowState = FormWindowState.Maximized;
        Splitter.Panel1.ResumeLayout(false);
        Splitter.Panel1.PerformLayout();
        Splitter.Panel2.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)Splitter).EndInit();
        Splitter.ResumeLayout(false);
        QueryEditorMenu.ResumeLayout(false);
        QueryEditorMenu.PerformLayout();
        OutputTabs.ResumeLayout(false);
        MessagePage.ResumeLayout(false);
        MessagePage.PerformLayout();
        ResumeLayout(false);
    }

    #endregion

    private SplitContainer Splitter;
    private Controls.SqlSyntaxEditor QueryEditor;
    private MenuStrip QueryEditorMenu;
    private ToolStripMenuItem EditMenu;
    private ToolStripMenuItem EditMenuFind;
    private ToolStripMenuItem EditMenuReplace;
    private ToolStripSeparator EditMenuClipDiv;
    private ToolStripMenuItem EditMenuCut;
    private ToolStripMenuItem EditMenuCopy;
    private ToolStripMenuItem EditMenuPaste;
    private ToolStripMenuItem EditMenuDelete;
    private ToolStripSeparator EditMenuSelectDiv;
    private ToolStripMenuItem EditMenuSelectAll;
    private ToolStripMenuItem QueryMenu;
    private ToolStripSeparator EditMenuInsertDiv;
    private ToolStripMenuItem EditMenuInsertFile;
    private ToolStripMenuItem QueryMenuExecute;
    private ToolStripMenuItem QueryMenuCancelStop;
    private ToolStripMenuItem QueryMenuParse;
    private ToolStripMenuItem TableMenu;
    private ToolStripMenuItem TableMenuCreateTableScript;
    private ToolStripMenuItem TableMenuCreateTableTemplate;
    private ToolStripMenuItem TableMenuUseTemplate;
    private ToolStripSeparator toolStripMenuItem4;
    private ToolTip ttp;
    private ImageList Images;
    private TabControl OutputTabs;
    private TabPage MessagePage;
    private TextBox MessagesText;
}
