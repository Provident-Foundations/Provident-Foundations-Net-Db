using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace NetDb.Management.Studio.Controls;


public class GlassPanel : Panel
{

    public GlassPanel()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
    }

    [Browsable(true),
    DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public Color GradientStart { get; set; } = Color.FromArgb(23, 58, 96);

    [Browsable(true),
        DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public Color GradientEnd { get; set; } = Color.FromArgb(7, 24, 43);

    protected override void OnPaintBackground(
        PaintEventArgs e)
    {
        if (Width <= 0 || Height <= 0)
            return;

        var bounds = ClientRectangle;

        using var background = new LinearGradientBrush(
            bounds,
            GradientStart,
            GradientEnd,
            LinearGradientMode.Vertical);

        e.Graphics.FillRectangle(background, bounds);

        int highlightHeight = Math.Max(1, Height * 45 / 100);
        var highlightBounds = new Rectangle(0, 0, Width, highlightHeight);

        using var highlight = new LinearGradientBrush(
            highlightBounds, Color.White, Color.Transparent,
            LinearGradientMode.Vertical);
        highlight.InterpolationColors = new ColorBlend
        {
            Colors = new[]
            {
        Color.FromArgb(110, Color.White),
        Color.FromArgb(45, Color.White),
        Color.FromArgb(8, Color.White)
    },
            Positions = new[] { 0f, 0.8f, 1f }
        };
        e.Graphics.FillRectangle(highlight, highlightBounds);

        using var topEdge = new Pen(Color.FromArgb(130, Color.White));
        e.Graphics.DrawLine(topEdge, 0, 0, Width - 1, 0);

        using var reflectionEdge = new Pen(Color.FromArgb(35, Color.White));
        e.Graphics.DrawLine(reflectionEdge, 0, highlightHeight - 1,
            Width - 1, highlightHeight - 1);

        using var bottomEdge = new Pen(Color.FromArgb(150, 3, 17, 33));
        e.Graphics.DrawLine(bottomEdge, 0, Height - 1, Width - 1, Height - 1);

        // Metallic bottom separator.
        using var border = new Pen(
            Color.FromArgb(160, 184, 181, 166));

        e.Graphics.DrawLine(
            border,
            0,
            Height - 1,
            Width,
            Height - 1);
    }
}