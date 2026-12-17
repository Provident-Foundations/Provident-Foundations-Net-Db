namespace NetDb.Management.Studio.Controls;

/// <summary>Finds and replaces text in a SQL editor.</summary>
internal sealed partial class TextReplaceDialog : Form
{
    private readonly RichTextBox? _editor;

    public TextReplaceDialog()
    {
        InitializeComponent();
        _findText.TextChanged += (_, _) => UpdateButtons();
        _findNext.Click += (_, _) => FindNext();
        _replace.Click += (_, _) => ReplaceNext();
        _replaceAll.Click += (_, _) => ReplaceAll();
        UpdateButtons();
    }

    public TextReplaceDialog(RichTextBox editor) : this()
    {
        _editor = editor;
        UpdateButtons();
    }

    private RichTextBoxFinds Options =>
        (_matchCase.Checked ? RichTextBoxFinds.MatchCase : RichTextBoxFinds.None) |
        (_wholeWord.Checked ? RichTextBoxFinds.WholeWord : RichTextBoxFinds.None);

    private void UpdateButtons()
    {
        bool available = _findText.TextLength > 0 && _editor is { ReadOnly: false };
        _findNext.Enabled = _replace.Enabled = _replaceAll.Enabled = available;
        _status.Text = string.Empty;
    }

    private bool FindNext()
    {
        if (_editor is null || _findText.TextLength == 0)
        {
            return false;
        }
        int start = _editor.SelectionStart + _editor.SelectionLength;
        int result = start < _editor.TextLength
            ? _editor.Find(_findText.Text, start, _editor.TextLength, Options) : -1;
        if (result < 0 && start > 0)
        {
            result = _editor.Find(_findText.Text, 0, _editor.TextLength, Options);
        }
        _status.Text = result < 0 ? "Text not found." : string.Empty;
        if (result >= 0)
        {
            _editor.ScrollToCaret();
        }
        return result >= 0;
    }

    private void ReplaceNext()
    {
        if (_editor is null || _editor.ReadOnly || _findText.TextLength == 0)
        {
            return;
        }
        int start = _editor.SelectionStart;
        int length = _editor.SelectionLength;
        bool selected = length == _findText.TextLength && length > 0 &&
            _editor.Find(_findText.Text, start, start + length, Options) == start;
        if (!selected && !FindNext())
        {
            return;
        }
        _editor.SelectedText = _replaceText.Text;
        _status.Text = "Replaced one occurrence.";
    }

    private void ReplaceAll()
    {
        if (_editor is null || _editor.ReadOnly || _findText.TextLength == 0)
        {
            return;
        }
        int count = 0;
        int start = 0;
        while (start < _editor.TextLength)
        {
            int result = _editor.Find(_findText.Text, start, _editor.TextLength, Options);
            if (result < 0)
            {
                break;
            }
            _editor.SelectedText = _replaceText.Text;
            start = result + _replaceText.TextLength;
            count++;
        }
        _status.Text = $"Replaced {count} occurrence(s).";
    }
}
