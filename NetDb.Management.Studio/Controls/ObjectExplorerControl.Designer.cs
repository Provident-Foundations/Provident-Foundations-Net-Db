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
            TitlePanel.BackColor = SystemColors.ActiveCaption;
            TitlePanel.Controls.Add(TitleLabel);
            TitlePanel.Controls.Add(CloseButton);
            TitlePanel.Dock = DockStyle.Top;
            TitlePanel.Font = new Font("Segoe UI", 9.75F);
            TitlePanel.ForeColor = SystemColors.ActiveCaptionText;
            TitlePanel.Location = new Point(0, 0);
            TitlePanel.Name = "TitlePanel";
            TitlePanel.Padding = new Padding(10, 0, 0, 0);
            TitlePanel.Size = new Size(784, 24);
            TitlePanel.TabIndex = 0;
            // 
            // TitleLabel
            // 
            TitleLabel.BackColor = Color.Transparent;
            TitleLabel.Dock = DockStyle.Fill;
            TitleLabel.Font = new Font("Segoe UI", 9.75F);
            TitleLabel.Location = new Point(10, 0);
            TitleLabel.Name = "TitleLabel";
            TitleLabel.Shadow = true;
            TitleLabel.Size = new Size(750, 24);
            TitleLabel.TabIndex = 1;
            TitleLabel.Text = " Object Explorer";
            TitleLabel.TextAlign = ContentAlignment.MiddleLeft;
            TitleLabel.UseCompatibleTextRendering = true;
            TitleLabel.VisualStylesMode = VisualStylesMode.Latest;
            // 
            // CloseButton
            // 
            CloseButton.BorderWidth = 0;
            CloseButton.Checked = false;
            CloseButton.Dock = DockStyle.Right;
            CloseButton.FlatStyle = FlatStyle.Flat;
            CloseButton.Font = new Font("Segoe MDL2 Assets", 9.75F, FontStyle.Regular, GraphicsUnit.Point, 0);
            CloseButton.HoverBorderColor = Color.Black;
            CloseButton.HoverDirection = System.Drawing.Drawing2D.LinearGradientMode.BackwardDiagonal;
            CloseButton.HoverEndColor = Color.FromArgb(255, 192, 192);
            CloseButton.HoverFont = new Font("Segoe MDL2 Assets", 8.25F);
            CloseButton.HoverForeColor = Color.Black;
            CloseButton.HoverStartColor = Color.FromArgb(255, 128, 128);
            CloseButton.Location = new Point(760, 0);
            CloseButton.Name = "CloseButton";
            CloseButton.NormalBorderColor = Color.Transparent;
            CloseButton.NormalDirection = System.Drawing.Drawing2D.LinearGradientMode.Horizontal;
            CloseButton.NormalEndColor = SystemColors.ButtonFace;
            CloseButton.NormalFont = new Font("Segoe MDL2 Assets", 7F);
            CloseButton.NormalForeColor = Color.Black;
            CloseButton.NormalStartColor = SystemColors.ActiveCaption;
            CloseButton.PressedBorderColor = Color.Gray;
            CloseButton.PressedDirection = System.Drawing.Drawing2D.LinearGradientMode.BackwardDiagonal;
            CloseButton.PressedEndColor = Color.Gray;
            CloseButton.PressedFont = new Font("Segoe MDL2 Assets", 8.25F, FontStyle.Bold, GraphicsUnit.Point, 0);
            CloseButton.PressedForeColor = SystemColors.ActiveCaption;
            CloseButton.PressedStartColor = SystemColors.ActiveCaptionText;
            CloseButton.Size = new Size(24, 24);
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
            DatabaseTreeControl.Location = new Point(0, 24);
            DatabaseTreeControl.Name = "DatabaseTreeControl";
            DatabaseTreeControl.SelectedImageIndex = 0;
            DatabaseTreeControl.Size = new Size(784, 489);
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
