#nullable enable

namespace NetDb.Management.Studio.Controls;

partial class SqlSyntaxEditor
{
    private System.ComponentModel.IContainer? components;

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        _highlightTimer = new System.Windows.Forms.Timer(components);
        _highlightTimer.Interval = 200;
        _highlightTimer.Tick += HandleHighlightTimerTick;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            components?.Dispose();
        }
        base.Dispose(disposing);
    }

    private System.Windows.Forms.Timer _highlightTimer = null!;
}
