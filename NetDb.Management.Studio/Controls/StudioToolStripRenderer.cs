using System.Drawing.Drawing2D;

namespace NetDb.Management.Studio.Controls;

/// <summary>Paints a subtle, system-color-based gradient on Studio's toolbars and menu bar.</summary>
internal sealed class StudioToolStripRenderer : ToolStripProfessionalRenderer
{
    internal static StudioToolStripRenderer Instance { get; } = new();

    private StudioToolStripRenderer() : base(new ProfessionalColorTable { UseSystemColors = true })
    {
    }

    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
    {
        if (e.ToolStrip is ToolStripDropDown || e.ToolStrip is StatusStrip || SystemInformation.HighContrast)
        {
            base.OnRenderToolStripBackground(e);
            return;
        }

        PaintGradient(e.Graphics, e.ToolStrip.ClientRectangle, SystemColors.Control, SystemColors.Window,
            SystemColors.Highlight, SystemColors.ControlText);
    }

    internal static void PaintGradient(Graphics graphics, Rectangle bounds, Color control, Color window, Color accent, Color text)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            return;
        }

        Color top = Blend(control, window, 0.4);
        Color bottom = Blend(control, accent, 0.08);
        if (Contrast(top, text) < 4.5 || Contrast(bottom, text) < 4.5)
        {
            top = bottom = control;
        }

        using var brush = new LinearGradientBrush(bounds, top, bottom, LinearGradientMode.Vertical);
        graphics.FillRectangle(brush, bounds);
    }

    private static Color Blend(Color from, Color to, double amount) => Color.FromArgb(
        (int)Math.Round(from.R + ((to.R - from.R) * amount)),
        (int)Math.Round(from.G + ((to.G - from.G) * amount)),
        (int)Math.Round(from.B + ((to.B - from.B) * amount)));

    private static double Contrast(Color first, Color second)
    {
        double a = Luminance(first);
        double b = Luminance(second);
        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }

    private static double Luminance(Color color)
    {
        static double Channel(byte value)
        {
            double component = value / 255.0;
            return component <= 0.04045 ? component / 12.92 : Math.Pow((component + 0.055) / 1.055, 2.4);
        }

        return (0.2126 * Channel(color.R)) + (0.7152 * Channel(color.G)) + (0.0722 * Channel(color.B));
    }
}
