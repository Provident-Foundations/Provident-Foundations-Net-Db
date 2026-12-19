namespace NetDb.Management.Studio.Controls;

/// <summary>Displays visible line numbers beside a SQL editor.</summary>
internal sealed class SqlEditorLineNumbers : Control
{
    private readonly SqlSyntaxEditor _editor;

    public SqlEditorLineNumbers(SqlSyntaxEditor editor)
    {
        _editor = editor;
        Dock = DockStyle.Left;
        AccessibleName = "SQL editor line numbers";
        SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        _editor.TextChanged += HandleEditorChanged;
        _editor.SelectionChanged += HandleEditorChanged;
        _editor.VScroll += HandleEditorChanged;
        _editor.FontChanged += HandleEditorChanged;
        _editor.ZoomChanged += HandleEditorChanged;
        UpdateWidth();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _editor.TextChanged -= HandleEditorChanged;
            _editor.SelectionChanged -= HandleEditorChanged;
            _editor.VScroll -= HandleEditorChanged;
            _editor.FontChanged -= HandleEditorChanged;
            _editor.ZoomChanged -= HandleEditorChanged;
        }
        base.Dispose(disposing);
    }

    private void HandleEditorChanged(object? sender, EventArgs e)
    {
        UpdateWidth();
        Invalidate();
    }

    private void UpdateWidth()
    {
        using Font font = new Font(_editor.Font.FontFamily, _editor.Font.SizeInPoints * _editor.ZoomFactor, _editor.Font.Style);
        int digits = Math.Max(2, (_editor.GetLineFromCharIndex(_editor.TextLength) + 1).ToString().Length);
        Width = TextRenderer.MeasureText(new string('9', digits), font).Width + (int)Math.Ceiling(8 * DeviceDpi / 96.0);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.Clear(SystemColors.Control);
        using Font font = new Font(_editor.Font.FontFamily, _editor.Font.SizeInPoints * _editor.ZoomFactor, _editor.Font.Style);
        int firstCharacter = _editor.GetCharIndexFromPosition(new Point(0, 0));
        int firstLine = _editor.GetLineFromCharIndex(firstCharacter);
        int currentLine = _editor.GetLineFromCharIndex(_editor.SelectionStart);
        int lineCount = _editor.GetLineFromCharIndex(_editor.TextLength) + 1;
        for (int line = firstLine; line < lineCount; line++)
        {
            int character = _editor.GetFirstCharIndexFromLine(line);
            if (character < 0)
            {
                break;
            }

            int y = _editor.GetPositionFromCharIndex(character).Y;
            if (y >= Height)
            {
                break;
            }

            int height = TextRenderer.MeasureText("0", font).Height;
            Rectangle bounds = new Rectangle(0, y, Width - 3, height);
            if (line == currentLine)
            {
                using SolidBrush brush = new SolidBrush(SystemColors.Highlight);
                e.Graphics.FillRectangle(brush, bounds);
            }
            TextRenderer.DrawText(e.Graphics, (line + 1).ToString(), font, bounds,
                line == currentLine ? SystemColors.HighlightText : SystemColors.ControlText,
                TextFormatFlags.Right | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
        }
    }
}
