namespace NetDb.Management.Studio.Controls
{
    partial class ObjectExplorerControl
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

        #region Component Designer generated code

        /// <summary> 
        /// Required method for Designer support - do not modify 
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            TitlePanel = new Provident.Foundations.WinForms.Controls.ProvidentContainerPanel();
            TitleLabel = new Provident.Foundations.WinForms.Controls.AdvancedLabel();
            CloseButton = new Provident.Foundations.WinForms.Controls.ProvidentButton();
            DatabaseTreeControl = new DatabaseTreeView();
            TitlePanel.SuspendLayout();
            SuspendLayout();
            // 
            // TitlePanel
            // 
            TitlePanel.BackColor = SystemColors.Highlight;
            TitlePanel.Controls.Add(TitleLabel);
            TitlePanel.Controls.Add(CloseButton);
            TitlePanel.Dock = DockStyle.Top;
            TitlePanel.Font = new Font("Segoe UI", 9.75F);
            TitlePanel.ForeColor = SystemColors.HighlightText;
            TitlePanel.Location = new Point(0, 0);
            TitlePanel.Name = "TitlePanel";
            TitlePanel.Padding = new Padding(10, 0, 0, 0);
            TitlePanel.Size = new Size(784, 32);
            TitlePanel.TabIndex = 0;
            // 
            // TitleLabel
            // 
            TitleLabel.BackColor = Color.Transparent;
            TitleLabel.Dock = DockStyle.Fill;
            TitleLabel.Font = new Font("Segoe UI", 9.75F, FontStyle.Bold);
            TitleLabel.ForeColor = SystemColors.HighlightText;
            TitleLabel.Location = new Point(10, 0);
            TitleLabel.Name = "TitleLabel";
            TitleLabel.Size = new Size(742, 32);
            TitleLabel.TabIndex = 1;
            TitleLabel.Text = " Object Explorer";
            TitleLabel.TextAlign = ContentAlignment.MiddleLeft;
            TitleLabel.UseCompatibleTextRendering = true;
            TitleLabel.VisualStylesMode = VisualStylesMode.Latest;
            // 
            // CloseButton
            // 
            CloseButton.AccessibleName = "Close Object Explorer";
            CloseButton.BorderWidth = 0;
            CloseButton.Checked = false;
            CloseButton.Dock = DockStyle.Right;
            CloseButton.FlatStyle = FlatStyle.Flat;
            CloseButton.Font = new Font("Segoe MDL2 Assets", 9.75F, FontStyle.Regular, GraphicsUnit.Point, 0);
            CloseButton.HoverBorderColor = SystemColors.Control;
            CloseButton.HoverDirection = System.Drawing.Drawing2D.LinearGradientMode.BackwardDiagonal;
            CloseButton.HoverEndColor = SystemColors.Control;
            CloseButton.HoverFont = new Font("Segoe MDL2 Assets", 8.25F);
            CloseButton.HoverForeColor = SystemColors.ControlText;
            CloseButton.HoverStartColor = SystemColors.Control;
            CloseButton.Location = new Point(752, 0);
            CloseButton.Name = "CloseButton";
            CloseButton.NormalBorderColor = Color.Transparent;
            CloseButton.NormalDirection = System.Drawing.Drawing2D.LinearGradientMode.Horizontal;
            CloseButton.NormalEndColor = SystemColors.Highlight;
            CloseButton.NormalFont = new Font("Segoe MDL2 Assets", 8.25F);
            CloseButton.NormalForeColor = SystemColors.HighlightText;
            CloseButton.NormalStartColor = SystemColors.Highlight;
            CloseButton.PressedBorderColor = SystemColors.Highlight;
            CloseButton.PressedDirection = System.Drawing.Drawing2D.LinearGradientMode.BackwardDiagonal;
            CloseButton.PressedEndColor = SystemColors.Highlight;
            CloseButton.PressedFont = new Font("Segoe MDL2 Assets", 8.25F, FontStyle.Bold, GraphicsUnit.Point, 0);
            CloseButton.PressedForeColor = SystemColors.HighlightText;
            CloseButton.PressedStartColor = SystemColors.Highlight;
            CloseButton.Size = new Size(32, 32);
            CloseButton.TabIndex = 0;
            CloseButton.Text = "";
            CloseButton.UseCompatibleTextRendering = true;
            CloseButton.UseVisualStyleBackColor = true;
            CloseButton.VisualStylesMode = VisualStylesMode.Latest;
            // 
            // DatabaseTreeControl
            // 
            DatabaseTreeControl.Dock = DockStyle.Fill;
            DatabaseTreeControl.ImageIndex = 0;
            DatabaseTreeControl.Location = new Point(0, 32);
            DatabaseTreeControl.Name = "DatabaseTreeControl";
            DatabaseTreeControl.SelectedImageIndex = 0;
            DatabaseTreeControl.Size = new Size(784, 481);
            DatabaseTreeControl.TabIndex = 1;
            // 
            // ObjectExplorerControl
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            Controls.Add(DatabaseTreeControl);
            Controls.Add(TitlePanel);
            Name = "ObjectExplorerControl";
            Size = new Size(784, 513);
            TitlePanel.ResumeLayout(false);
            ResumeLayout(false);
        }

        #endregion

        private Provident.Foundations.WinForms.Controls.ProvidentContainerPanel TitlePanel;
        private Provident.Foundations.WinForms.Controls.AdvancedLabel TitleLabel;
        private Provident.Foundations.WinForms.Controls.ProvidentButton CloseButton;
        private DatabaseTreeView DatabaseTreeControl;
    }
}
