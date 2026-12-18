namespace NetDb.Management.Studio.MainUI
{
    partial class ImportDialog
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(ImportDialog));
            OpenFileButton = new Provident.Foundations.WinForms.CommonDialogs.FileOpenEllipseButton();
            ImportText = new TextBox();
            InstructLabel = new Provident.Foundations.WinForms.Controls.MetallicLabel();
            metallicLabel1 = new Provident.Foundations.WinForms.Controls.MetallicLabel();
            ButtonPanel = new Provident.Foundations.WinForms.Controls.GlassPanel();
            CloseButton = new Provident.Foundations.WinForms.Controls.GlassButton();
            ImportButton = new Provident.Foundations.WinForms.Controls.GlassButton();
            glassPanel1 = new Provident.Foundations.WinForms.Controls.GlassPanel();
            OptionsGroup = new GroupBox();
            comboBox1 = new ComboBox();
            AddToTableOption = new RadioButton();
            textBox2 = new TextBox();
            NewTableOption = new RadioButton();
            ButtonPanel.SuspendLayout();
            glassPanel1.SuspendLayout();
            OptionsGroup.SuspendLayout();
            SuspendLayout();
            // 
            // OpenFileButton
            // 
            OpenFileButton.AddExtension = false;
            OpenFileButton.AddToRecent = false;
            OpenFileButton.AutoUpgradeEnabled = false;
            OpenFileButton.BorderWidth = 1;
            OpenFileButton.Checked = false;
            OpenFileButton.CheckFileExists = false;
            OpenFileButton.CheckPathExists = false;
            OpenFileButton.DefaultExt = null;
            OpenFileButton.Filter = null;
            OpenFileButton.FilterIndex = -1;
            OpenFileButton.HoverBorderColor = Color.Gray;
            OpenFileButton.HoverDirection = System.Drawing.Drawing2D.LinearGradientMode.BackwardDiagonal;
            OpenFileButton.HoverEndColor = Color.FromArgb(224, 224, 224);
            OpenFileButton.HoverFont = new Font("Segoe UI", 9.75F);
            OpenFileButton.HoverForeColor = Color.Black;
            OpenFileButton.HoverStartColor = Color.FromArgb(218, 194, 204);
            OpenFileButton.InitialDirectory = null;
            OpenFileButton.Location = new Point(487, 43);
            OpenFileButton.Multiselect = false;
            OpenFileButton.Name = "OpenFileButton";
            OpenFileButton.NormalBorderColor = Color.Gray;
            OpenFileButton.NormalDirection = System.Drawing.Drawing2D.LinearGradientMode.ForwardDiagonal;
            OpenFileButton.NormalEndColor = Color.Silver;
            OpenFileButton.NormalFont = new Font("Segoe UI", 9.75F);
            OpenFileButton.NormalForeColor = Color.Black;
            OpenFileButton.NormalStartColor = Color.FromArgb(248, 248, 248);
            OpenFileButton.PressedBorderColor = Color.Gray;
            OpenFileButton.PressedDirection = System.Drawing.Drawing2D.LinearGradientMode.BackwardDiagonal;
            OpenFileButton.PressedEndColor = Color.FromArgb(174, 45, 61);
            OpenFileButton.PressedFont = new Font("Segoe UI", 9.75F);
            OpenFileButton.PressedForeColor = Color.White;
            OpenFileButton.PressedStartColor = Color.Gray;
            OpenFileButton.ReadOnlyChecked = false;
            OpenFileButton.RestoreDirectory = false;
            OpenFileButton.SelectReadOnly = false;
            OpenFileButton.ShowHelp = false;
            OpenFileButton.ShowHiddenFiles = false;
            OpenFileButton.ShowPreview = false;
            OpenFileButton.ShowReadOnly = false;
            OpenFileButton.Size = new Size(36, 32);
            OpenFileButton.SupportMultiDottedExtensions = false;
            OpenFileButton.TabIndex = 3;
            OpenFileButton.Text = "...";
            OpenFileButton.Title = null;
            OpenFileButton.UseVisualStyleBackColor = true;
            // 
            // ImportText
            // 
            ImportText.BorderStyle = BorderStyle.FixedSingle;
            ImportText.HideSelection = false;
            ImportText.Location = new Point(10, 45);
            ImportText.Name = "ImportText";
            ImportText.Size = new Size(476, 30);
            ImportText.TabIndex = 2;
            ImportText.VisualStylesMode = VisualStylesMode.Latest;
            // 
            // InstructLabel
            // 
            InstructLabel.AutoSize = true;
            InstructLabel.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point, 0);
            InstructLabel.ForeColor = Color.FromArgb(128, 0, 0, 0);
            InstructLabel.GradientDarkColor = Color.FromArgb(128, 0, 0, 0);
            InstructLabel.GradientEndColor = Color.FromArgb(128, 128, 128, 128);
            InstructLabel.GradientMidColor = Color.FromArgb(128, 0, 0, 0);
            InstructLabel.GradientStartColor = Color.FromArgb(128, 64, 64, 64);
            InstructLabel.Location = new Point(0, 23);
            InstructLabel.Name = "InstructLabel";
            InstructLabel.ShadowSize = 8;
            InstructLabel.Size = new Size(257, 21);
            InstructLabel.TabIndex = 1;
            InstructLabel.Text = "Select a file with data to import into one table.";
            InstructLabel.TextAlign = ContentAlignment.MiddleLeft;
            InstructLabel.UseCompatibleTextRendering = true;
            // 
            // metallicLabel1
            // 
            metallicLabel1.BackColor = Color.Transparent;
            metallicLabel1.FlatStyle = FlatStyle.Flat;
            metallicLabel1.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            metallicLabel1.ForeColor = Color.Navy;
            metallicLabel1.GradientDarkColor = Color.FromArgb(128, 0, 0, 64);
            metallicLabel1.GradientEndColor = Color.FromArgb(0, 0, 192);
            metallicLabel1.GradientMidColor = Color.Navy;
            metallicLabel1.GradientStartColor = Color.DarkBlue;
            metallicLabel1.Location = new Point(0, 2);
            metallicLabel1.Name = "metallicLabel1";
            metallicLabel1.ShadowSize = 5;
            metallicLabel1.Size = new Size(164, 28);
            metallicLabel1.TabIndex = 0;
            metallicLabel1.Text = "Select File To Import";
            metallicLabel1.TextAlign = ContentAlignment.MiddleLeft;
            metallicLabel1.UseCompatibleTextRendering = true;
            metallicLabel1.VisualStylesMode = VisualStylesMode.Classic;
            // 
            // ButtonPanel
            // 
            ButtonPanel.BackColor = Color.Transparent;
            ButtonPanel.Controls.Add(CloseButton);
            ButtonPanel.Controls.Add(ImportButton);
            ButtonPanel.CornerRadius = 8;
            ButtonPanel.Dock = DockStyle.Bottom;
            ButtonPanel.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            ButtonPanel.ForeColor = Color.FromArgb(25, 45, 65);
            ButtonPanel.GlassOpacity = 75;
            ButtonPanel.GradientAngle = 90F;
            ButtonPanel.GradientEnd = Color.FromArgb(128, 128, 255);
            ButtonPanel.GradientStart = Color.CornflowerBlue;
            ButtonPanel.Location = new Point(0, 213);
            ButtonPanel.Name = "ButtonPanel";
            ButtonPanel.Size = new Size(529, 57);
            ButtonPanel.TabIndex = 18;
            ButtonPanel.TabStop = true;
            ButtonPanel.Text = "Glass Button";
            ButtonPanel.UseGradient = true;
            // 
            // CloseButton
            // 
            CloseButton.BackColor = Color.Transparent;
            CloseButton.CornerRadius = 8;
            CloseButton.FlatAppearance.BorderSize = 0;
            CloseButton.FlatStyle = FlatStyle.Flat;
            CloseButton.GlassHighlightStrength = 30;
            CloseButton.GradientColor1 = Color.FromArgb(255, 192, 192);
            CloseButton.GradientColor2 = Color.FromArgb(192, 0, 0);
            CloseButton.Location = new Point(375, 4);
            CloseButton.Name = "CloseButton";
            CloseButton.ShadowOffsetY = 1;
            CloseButton.Size = new Size(152, 52);
            CloseButton.TabIndex = 16;
            CloseButton.Text = "Cancel";
            CloseButton.UseCompatibleTextRendering = true;
            CloseButton.UseVisualStyleBackColor = false;
            CloseButton.VisualStylesMode = VisualStylesMode.Latest;
            // 
            // ImportButton
            // 
            ImportButton.BackColor = Color.Transparent;
            ImportButton.CornerRadius = 8;
            ImportButton.FlatAppearance.BorderSize = 0;
            ImportButton.FlatStyle = FlatStyle.Flat;
            ImportButton.GlassHighlightColor = Color.WhiteSmoke;
            ImportButton.GlassHighlightStrength = 30;
            ImportButton.GradientAngle = 45F;
            ImportButton.GradientColor1 = Color.Transparent;
            ImportButton.Location = new Point(229, 4);
            ImportButton.Name = "ImportButton";
            ImportButton.ShadowOffsetY = 1;
            ImportButton.Size = new Size(152, 52);
            ImportButton.TabIndex = 15;
            ImportButton.Text = "Import";
            ImportButton.UseCompatibleTextRendering = true;
            ImportButton.UseVisualStyleBackColor = false;
            ImportButton.VisualStylesMode = VisualStylesMode.Latest;
            // 
            // glassPanel1
            // 
            glassPanel1.BackColor = Color.Transparent;
            glassPanel1.Controls.Add(OptionsGroup);
            glassPanel1.CornerRadius = 16;
            glassPanel1.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            glassPanel1.ForeColor = Color.FromArgb(25, 45, 65);
            glassPanel1.GlassOpacity = 75;
            glassPanel1.GradientAngle = 90F;
            glassPanel1.GradientEnd = Color.FromArgb(128, 128, 255);
            glassPanel1.GradientStart = Color.CornflowerBlue;
            glassPanel1.Location = new Point(5, 88);
            glassPanel1.Name = "glassPanel1";
            glassPanel1.Size = new Size(525, 121);
            glassPanel1.TabIndex = 4;
            glassPanel1.TabStop = true;
            glassPanel1.UseGradient = true;
            // 
            // OptionsGroup
            // 
            OptionsGroup.BackColor = Color.Transparent;
            OptionsGroup.Controls.Add(comboBox1);
            OptionsGroup.Controls.Add(AddToTableOption);
            OptionsGroup.Controls.Add(textBox2);
            OptionsGroup.Controls.Add(NewTableOption);
            OptionsGroup.FlatStyle = FlatStyle.Flat;
            OptionsGroup.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            OptionsGroup.ForeColor = Color.Black;
            OptionsGroup.Location = new Point(5, 5);
            OptionsGroup.Name = "OptionsGroup";
            OptionsGroup.Size = new Size(495, 107);
            OptionsGroup.TabIndex = 5;
            OptionsGroup.TabStop = false;
            OptionsGroup.Text = "Import &Options:";
            OptionsGroup.UseCompatibleTextRendering = true;
            OptionsGroup.VisualStylesMode = VisualStylesMode.Latest;
            // 
            // comboBox1
            // 
            comboBox1.FlatStyle = FlatStyle.Popup;
            comboBox1.FormattingEnabled = true;
            comboBox1.Location = new Point(202, 70);
            comboBox1.Name = "comboBox1";
            comboBox1.Size = new Size(293, 32);
            comboBox1.TabIndex = 3;
            comboBox1.Visible = false;
            comboBox1.VisualStylesMode = VisualStylesMode.Latest;
            // 
            // AddToTableOption
            // 
            AddToTableOption.AutoSize = true;
            AddToTableOption.BackColor = Color.Transparent;
            AddToTableOption.Font = new Font("Segoe UI", 12F, FontStyle.Regular, GraphicsUnit.Point, 0);
            AddToTableOption.Location = new Point(20, 70);
            AddToTableOption.Name = "AddToTableOption";
            AddToTableOption.Size = new Size(189, 28);
            AddToTableOption.TabIndex = 2;
            AddToTableOption.Text = "Add To Existing Table";
            AddToTableOption.UseCompatibleTextRendering = true;
            AddToTableOption.UseVisualStyleBackColor = false;
            AddToTableOption.VisualStylesMode = VisualStylesMode.Latest;
            // 
            // textBox2
            // 
            textBox2.BorderStyle = BorderStyle.FixedSingle;
            textBox2.Location = new Point(202, 30);
            textBox2.Name = "textBox2";
            textBox2.Size = new Size(305, 30);
            textBox2.TabIndex = 1;
            textBox2.VisualStylesMode = VisualStylesMode.Latest;
            // 
            // NewTableOption
            // 
            NewTableOption.AutoSize = true;
            NewTableOption.BackColor = Color.Transparent;
            NewTableOption.Checked = true;
            NewTableOption.Font = new Font("Segoe UI", 12F, FontStyle.Regular, GraphicsUnit.Point, 0);
            NewTableOption.Location = new Point(20, 30);
            NewTableOption.Name = "NewTableOption";
            NewTableOption.Size = new Size(160, 28);
            NewTableOption.TabIndex = 0;
            NewTableOption.TabStop = true;
            NewTableOption.Text = "Create New Table";
            NewTableOption.UseCompatibleTextRendering = true;
            NewTableOption.UseVisualStyleBackColor = false;
            NewTableOption.VisualStylesMode = VisualStylesMode.Latest;
            // 
            // ImportDialog
            // 
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(529, 270);
            ControlBox = false;
            Controls.Add(glassPanel1);
            Controls.Add(ButtonPanel);
            Controls.Add(metallicLabel1);
            Controls.Add(InstructLabel);
            Controls.Add(ImportText);
            Controls.Add(OpenFileButton);
            Font = new Font("Segoe UI", 12F, FontStyle.Regular, GraphicsUnit.Point, 0);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            FormRevealMode = FormRevealMode.Deferred;
            Icon = (Icon)resources.GetObject("$this.Icon");
            KeyPreview = true;
            Name = "ImportDialog";
            ShowIcon = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterScreen;
            Text = "Import Data";
            VisualStylesMode = VisualStylesMode.Latest;
            ButtonPanel.ResumeLayout(false);
            glassPanel1.ResumeLayout(false);
            OptionsGroup.ResumeLayout(false);
            OptionsGroup.PerformLayout();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion
        private Provident.Foundations.WinForms.CommonDialogs.FileOpenEllipseButton OpenFileButton;
        private TextBox ImportText;
        private Provident.Foundations.WinForms.Controls.MetallicLabel InstructLabel;
        private RadioButton radioButton2;
        private Provident.Foundations.WinForms.Controls.MetallicLabel metallicLabel1;
        private Provident.Foundations.WinForms.Controls.GlassPanel ButtonPanel;
        private Provident.Foundations.WinForms.Controls.GlassButton CloseButton;
        private Provident.Foundations.WinForms.Controls.GlassButton ImportButton;
        private Provident.Foundations.WinForms.Controls.GlassPanel glassPanel1;
        private GroupBox OptionsGroup;
        private ComboBox comboBox1;
        private RadioButton AddToTableOption;
        private TextBox textBox2;
        private RadioButton NewTableOption;
    }
}