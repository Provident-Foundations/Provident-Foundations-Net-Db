namespace NetDb.Management.Studio.Controls
{
    partial class TextFindDialog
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
            SearchText = new TextBox();
            MatchCaseCheck = new CheckBox();
            MatchWordCheck = new CheckBox();
            FindPreviousButton = new Provident.Foundations.WinForms.Controls.ProvidentButton();
            FindNextButton = new Provident.Foundations.WinForms.Controls.ProvidentButton();
            CloseButton = new Provident.Foundations.WinForms.Controls.ProvidentButton();
            ttp = new ToolTip(components);
            SuspendLayout();
            // 
            // SearchText
            // 
            SearchText.AcceptsReturn = true;
            SearchText.Location = new Point(10, 10);
            SearchText.Name = "SearchText";
            SearchText.PlaceholderText = "(Enter the text to find here)";
            SearchText.Size = new Size(500, 32);
            SearchText.TabIndex = 0;
            ttp.SetToolTip(SearchText, "Enter the text to search for.");
            SearchText.VisualStylesMode = VisualStylesMode.Latest;
            // 
            // MatchCaseCheck
            // 
            MatchCaseCheck.AutoSize = true;
            MatchCaseCheck.Location = new Point(12, 47);
            MatchCaseCheck.Name = "MatchCaseCheck";
            MatchCaseCheck.Size = new Size(116, 25);
            MatchCaseCheck.TabIndex = 1;
            MatchCaseCheck.Text = "Match Case";
            ttp.SetToolTip(MatchCaseCheck, "Check to make sure the case is an exact match.");
            MatchCaseCheck.UseVisualStyleBackColor = true;
            // 
            // MatchWordCheck
            // 
            MatchWordCheck.AutoSize = true;
            MatchWordCheck.Location = new Point(12, 78);
            MatchWordCheck.Name = "MatchWordCheck";
            MatchWordCheck.Size = new Size(207, 25);
            MatchWordCheck.TabIndex = 2;
            MatchWordCheck.Text = "Match Whole Word Only";
            ttp.SetToolTip(MatchWordCheck, "Check to find only seperate words that match the search text.");
            MatchWordCheck.UseVisualStyleBackColor = true;
            // 
            // FindPreviousButton
            // 
            FindPreviousButton.BorderWidth = 1;
            FindPreviousButton.Checked = false;
            FindPreviousButton.HoverBorderColor = Color.Gray;
            FindPreviousButton.HoverDirection = System.Drawing.Drawing2D.LinearGradientMode.BackwardDiagonal;
            FindPreviousButton.HoverEndColor = Color.FromArgb(224, 224, 224);
            FindPreviousButton.HoverFont = new Font("Segoe UI", 12F);
            FindPreviousButton.HoverForeColor = Color.Black;
            FindPreviousButton.HoverStartColor = Color.FromArgb(218, 194, 204);
            FindPreviousButton.Location = new Point(515, 56);
            FindPreviousButton.Name = "FindPreviousButton";
            FindPreviousButton.NormalBorderColor = Color.Gray;
            FindPreviousButton.NormalDirection = System.Drawing.Drawing2D.LinearGradientMode.ForwardDiagonal;
            FindPreviousButton.NormalEndColor = Color.Silver;
            FindPreviousButton.NormalFont = new Font("Segoe UI", 12F);
            FindPreviousButton.NormalForeColor = Color.Black;
            FindPreviousButton.NormalStartColor = Color.FromArgb(248, 248, 248);
            FindPreviousButton.PressedBorderColor = Color.Gray;
            FindPreviousButton.PressedDirection = System.Drawing.Drawing2D.LinearGradientMode.BackwardDiagonal;
            FindPreviousButton.PressedEndColor = Color.FromArgb(174, 45, 61);
            FindPreviousButton.PressedFont = new Font("Segoe UI", 12F);
            FindPreviousButton.PressedForeColor = Color.White;
            FindPreviousButton.PressedStartColor = Color.Gray;
            FindPreviousButton.Size = new Size(120, 40);
            FindPreviousButton.TabIndex = 4;
            FindPreviousButton.Text = "Find &Previous";
            ttp.SetToolTip(FindPreviousButton, "Find the previous item.");
            FindPreviousButton.UseVisualStyleBackColor = true;
            FindPreviousButton.VisualStylesMode = VisualStylesMode.Latest;
            // 
            // FindNextButton
            // 
            FindNextButton.BorderWidth = 1;
            FindNextButton.Checked = false;
            FindNextButton.HoverBorderColor = Color.Gray;
            FindNextButton.HoverDirection = System.Drawing.Drawing2D.LinearGradientMode.BackwardDiagonal;
            FindNextButton.HoverEndColor = Color.FromArgb(224, 224, 224);
            FindNextButton.HoverFont = new Font("Segoe UI", 12F);
            FindNextButton.HoverForeColor = Color.Black;
            FindNextButton.HoverStartColor = Color.FromArgb(218, 194, 204);
            FindNextButton.Location = new Point(515, 10);
            FindNextButton.Name = "FindNextButton";
            FindNextButton.NormalBorderColor = Color.Gray;
            FindNextButton.NormalDirection = System.Drawing.Drawing2D.LinearGradientMode.ForwardDiagonal;
            FindNextButton.NormalEndColor = Color.Silver;
            FindNextButton.NormalFont = new Font("Segoe UI", 12F, FontStyle.Regular, GraphicsUnit.Point, 0);
            FindNextButton.NormalForeColor = Color.Black;
            FindNextButton.NormalStartColor = Color.FromArgb(248, 248, 248);
            FindNextButton.PressedBorderColor = Color.Gray;
            FindNextButton.PressedDirection = System.Drawing.Drawing2D.LinearGradientMode.BackwardDiagonal;
            FindNextButton.PressedEndColor = Color.FromArgb(174, 45, 61);
            FindNextButton.PressedFont = new Font("Segoe UI", 12F);
            FindNextButton.PressedForeColor = Color.White;
            FindNextButton.PressedStartColor = Color.Gray;
            FindNextButton.Size = new Size(120, 40);
            FindNextButton.TabIndex = 3;
            FindNextButton.Text = "Find &Next";
            ttp.SetToolTip(FindNextButton, "Find the next item.");
            FindNextButton.UseVisualStyleBackColor = true;
            FindNextButton.VisualStylesMode = VisualStylesMode.Latest;
            // 
            // CloseButton
            // 
            CloseButton.BorderWidth = 1;
            CloseButton.Checked = false;
            CloseButton.HoverBorderColor = Color.Gray;
            CloseButton.HoverDirection = System.Drawing.Drawing2D.LinearGradientMode.BackwardDiagonal;
            CloseButton.HoverEndColor = Color.FromArgb(224, 224, 224);
            CloseButton.HoverFont = new Font("Segoe UI", 12F);
            CloseButton.HoverForeColor = Color.Black;
            CloseButton.HoverStartColor = Color.FromArgb(218, 194, 204);
            CloseButton.Location = new Point(515, 102);
            CloseButton.Name = "CloseButton";
            CloseButton.NormalBorderColor = Color.Gray;
            CloseButton.NormalDirection = System.Drawing.Drawing2D.LinearGradientMode.ForwardDiagonal;
            CloseButton.NormalEndColor = Color.Silver;
            CloseButton.NormalFont = new Font("Segoe UI", 12F);
            CloseButton.NormalForeColor = Color.Black;
            CloseButton.NormalStartColor = Color.FromArgb(248, 248, 248);
            CloseButton.PressedBorderColor = Color.Gray;
            CloseButton.PressedDirection = System.Drawing.Drawing2D.LinearGradientMode.BackwardDiagonal;
            CloseButton.PressedEndColor = Color.FromArgb(174, 45, 61);
            CloseButton.PressedFont = new Font("Segoe UI", 12F);
            CloseButton.PressedForeColor = Color.White;
            CloseButton.PressedStartColor = Color.Gray;
            CloseButton.Size = new Size(120, 40);
            CloseButton.TabIndex = 5;
            CloseButton.Text = "Close";
            ttp.SetToolTip(CloseButton, "Close this window.");
            CloseButton.UseVisualStyleBackColor = true;
            // 
            // TextFindDialog
            // 
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(642, 148);
            Controls.Add(CloseButton);
            Controls.Add(FindNextButton);
            Controls.Add(FindPreviousButton);
            Controls.Add(MatchWordCheck);
            Controls.Add(MatchCaseCheck);
            Controls.Add(SearchText);
            Font = new Font("Segoe UI", 12F, FontStyle.Regular, GraphicsUnit.Point, 0);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            FormRevealMode = FormRevealMode.Deferred;
            KeyPreview = true;
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "TextFindDialog";
            Opacity = 0.8D;
            ShowIcon = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterScreen;
            Text = "Find";
            VisualStylesMode = VisualStylesMode.Latest;
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private TextBox SearchText;
        private CheckBox MatchCaseCheck;
        private CheckBox MatchWordCheck;
        private Provident.Foundations.WinForms.Controls.ProvidentButton FindPreviousButton;
        private Provident.Foundations.WinForms.Controls.ProvidentButton FindNextButton;
        private Provident.Foundations.WinForms.Controls.ProvidentButton CloseButton;
        private ToolTip ttp;
    }
}