namespace NetDb.Management.Studio.Controls
{
    partial class DatabaseTreeView
    {
        /// <summary> 
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components;

        #region Component Designer generated code

        /// <summary> 
        /// Required method for Designer support - do not modify 
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            TableMenu = new ContextMenuStrip(components);
            TableMenuSelectTop1000 = new ToolStripMenuItem();
            TableMenuEditRows = new ToolStripMenuItem();
            TableMenuDesign = new ToolStripMenuItem();
            TableMenuSelectDiv = new ToolStripSeparator();
            TableMenuScriptCreate = new ToolStripMenuItem();
            TableMenu.SuspendLayout();
            SuspendLayout();
            // 
            // TableMenu
            // 
            TableMenu.BackColor = SystemColors.Control;
            TableMenu.Items.AddRange(new ToolStripItem[] { TableMenuSelectTop1000, TableMenuEditRows, TableMenuDesign, TableMenuSelectDiv, TableMenuScriptCreate});
            TableMenu.Name = "CMenu";
            TableMenu.Size = new Size(186, 120);
            TableMenu.VisualStylesMode = VisualStylesMode.Latest;
            // 
            // TableMenuSelectTop1000
            // 
            TableMenuSelectTop1000.Image = Properties.Resources.SelectRows;
            TableMenuSelectTop1000.Name = "TableMenuSelectTop1000";
            TableMenuSelectTop1000.Size = new Size(237, 22);
            TableMenuSelectTop1000.Text = "Select Top 1000 Rows";
            TableMenuSelectTop1000.ToolTipText = "Selects the TOP 1000 rows from the table.";
            // 
            // TableMenuEditRows
            // 
            TableMenuEditRows.Name = "TableMenuEditRows";
            TableMenuEditRows.Size = new Size(237, 22);
            TableMenuEditRows.Text = "Edit Rows";
            TableMenuEditRows.ToolTipText = "Edits database rows in the table";
            // 
            // TableMenuDesign
            // 
            TableMenuDesign.Name = "TableMenuDesign";
            TableMenuDesign.Size = new Size(237, 22);
            TableMenuDesign.Text = "Design Table...";
            TableMenuDesign.ToolTipText = "Opens the table in the table designer.";
            // 
            // TableMenuSelectDiv
            // 
            TableMenuSelectDiv.Name = "TableMenuSelectDiv";
            TableMenuSelectDiv.Size = new Size(234, 6);
            // 
            // TableMenuScriptCreate
            // 
            TableMenuScriptCreate.Name = "TableMenuScriptCreate";
            TableMenuScriptCreate.Size = new Size(185, 22);
            TableMenuScriptCreate.Text = "Script CREATE TABLE";
            TableMenuScriptCreate.ToolTipText = "Generates the SQL for creating the table.";
            // 
            // DatabaseTreeView
            // 
            LineColor = Color.Black;
            TableMenu.ResumeLayout(false);
            ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.ContextMenuStrip TableMenu;
        private System.Windows.Forms.ToolStripMenuItem TableMenuGenInsert;
        private System.Windows.Forms.ToolStripMenuItem TableMenuGenUpdate;
        private System.Windows.Forms.ToolStripMenuItem TableMenuGenDelete;
        private System.Windows.Forms.ToolStripMenuItem TableMenuSelectTop1000;
        private System.Windows.Forms.ToolStripMenuItem TableMenuEditRows;
        private System.Windows.Forms.ToolStripMenuItem TableMenuDesign;
        private System.Windows.Forms.ToolStripMenuItem TableMenuGenAllSp;
        private System.Windows.Forms.ToolStripMenuItem TableMenuGenDataDefinition;
        private System.Windows.Forms.ToolStripMenuItem TableMenuGenDataAccess;
        private System.Windows.Forms.ToolStripSeparator TableMenuSelectDiv;
        private System.Windows.Forms.ToolStripSeparator TableMenuGenAllDiv;
        private System.Windows.Forms.ToolStripSeparator TableMenuGenClassesDiv;
        private System.Windows.Forms.ToolStripMenuItem TableMenuGenEditProfile;
        private System.Windows.Forms.ToolStripSeparator TableMenuGenEditDiv;
        private System.Windows.Forms.ToolStripMenuItem TableMenuScriptCreate;

    }
}
