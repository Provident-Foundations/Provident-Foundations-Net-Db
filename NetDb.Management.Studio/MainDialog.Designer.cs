#nullable enable

namespace NetDb.Management.Studio;

partial class MainDialog
{
    private System.ComponentModel.IContainer? components;

    /// <inheritdoc/>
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
        components = new System.ComponentModel.Container();
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(1200, 760);
        MinimumSize = new Size(750, 500);
        IsMdiContainer = true;
        StartPosition = FormStartPosition.CenterScreen;
        Text = "NetDb Management Studio";
    }
}
