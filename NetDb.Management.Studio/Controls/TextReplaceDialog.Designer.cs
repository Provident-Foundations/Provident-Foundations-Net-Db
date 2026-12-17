namespace NetDb.Management.Studio.Controls;

partial class TextReplaceDialog
{
    private System.ComponentModel.IContainer? components;
    private Label _findLabel = null!;
    private Label _replaceLabel = null!;
    private TextBox _findText = null!;
    private TextBox _replaceText = null!;
    private CheckBox _matchCase = null!;
    private CheckBox _wholeWord = null!;
    private Button _findNext = null!;
    private Button _replace = null!;
    private Button _replaceAll = null!;
    private Button _close = null!;
    private Label _status = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            components?.Dispose();
        }
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        _findLabel = new Label();
        _replaceLabel = new Label();
        _findText = new TextBox();
        _replaceText = new TextBox();
        _matchCase = new CheckBox();
        _wholeWord = new CheckBox();
        _findNext = new Button();
        _replace = new Button();
        _replaceAll = new Button();
        _close = new Button();
        _status = new Label();
        SuspendLayout();
        _findLabel.AutoSize = true;
        _findLabel.Location = new Point(12, 15);
        _findLabel.Text = "Find what:";
        _replaceLabel.AutoSize = true;
        _replaceLabel.Location = new Point(12, 47);
        _replaceLabel.Text = "Replace with:";
        _findText.Location = new Point(105, 12);
        _findText.Name = "_findText";
        _findText.Size = new Size(280, 23);
        _findText.TabIndex = 0;
        _replaceText.Location = new Point(105, 44);
        _replaceText.Name = "_replaceText";
        _replaceText.Size = new Size(280, 23);
        _replaceText.TabIndex = 1;
        _matchCase.AutoSize = true;
        _matchCase.Location = new Point(105, 77);
        _matchCase.Name = "_matchCase";
        _matchCase.Text = "Match case";
        _matchCase.TabIndex = 2;
        _wholeWord.AutoSize = true;
        _wholeWord.Location = new Point(215, 77);
        _wholeWord.Name = "_wholeWord";
        _wholeWord.Text = "Match whole word";
        _wholeWord.TabIndex = 3;
        _findNext.Location = new Point(400, 10);
        _findNext.Name = "_findNext";
        _findNext.Size = new Size(95, 27);
        _findNext.Text = "Find &Next";
        _findNext.TabIndex = 4;
        _replace.Location = new Point(400, 42);
        _replace.Name = "_replace";
        _replace.Size = new Size(95, 27);
        _replace.Text = "&Replace";
        _replace.TabIndex = 5;
        _replaceAll.Location = new Point(400, 74);
        _replaceAll.Name = "_replaceAll";
        _replaceAll.Size = new Size(95, 27);
        _replaceAll.Text = "Replace &All";
        _replaceAll.TabIndex = 6;
        _close.DialogResult = DialogResult.Cancel;
        _close.Location = new Point(400, 106);
        _close.Name = "_close";
        _close.Size = new Size(95, 27);
        _close.Text = "Close";
        _close.TabIndex = 7;
        _status.AutoSize = false;
        _status.Location = new Point(12, 110);
        _status.Name = "_status";
        _status.Size = new Size(370, 23);
        AcceptButton = _findNext;
        CancelButton = _close;
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(509, 148);
        Controls.AddRange(new Control[] { _findLabel, _replaceLabel, _findText, _replaceText, _matchCase, _wholeWord, _findNext, _replace, _replaceAll, _close, _status });
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "TextReplaceDialog";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Replace";
        ResumeLayout(false);
        PerformLayout();
    }
}
