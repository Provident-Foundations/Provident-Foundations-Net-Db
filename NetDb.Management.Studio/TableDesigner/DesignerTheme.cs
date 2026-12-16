using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace NetDb.Management.Studio.TableDesigner;

/// <summary>
/// The fonts, colors and small drawings the table designer shares, chosen to match the main window:
/// system colors, Segoe UI, and the system highlight color as the accent.
/// </summary>
internal static class DesignerTheme
{
    #region Public Constants
    /// <summary>
    /// The name of the icon font the main window uses for its glyphs.
    /// </summary>
    public const string GlyphFontName = "Segoe MDL2 Assets";
    #endregion

    #region Public Properties
    /// <summary>
    /// Gets the font used for text.
    /// </summary>
    public static Font TextFont { get; } = new("Segoe UI", 9.75F);

    /// <summary>
    /// Gets the bold version of <see cref="TextFont"/>.
    /// </summary>
    public static Font BoldFont { get; } = new("Segoe UI", 9.75F, FontStyle.Bold);

    /// <summary>
    /// Gets the italic version of <see cref="TextFont"/>, used for hints.
    /// </summary>
    public static Font HintFont { get; } = new("Segoe UI", 9.75F, FontStyle.Italic);

    /// <summary>
    /// Gets the color of the accent bands and selections.
    /// </summary>
    public static Color Accent => SystemColors.Highlight;

    /// <summary>
    /// Gets the color of text on the accent.
    /// </summary>
    public static Color AccentText => SystemColors.HighlightText;

    /// <summary>
    /// Gets the color that marks a column or key added since the table was saved.
    /// </summary>
    public static Color Added { get; } = Color.FromArgb(46, 160, 67);

    /// <summary>
    /// Gets the color that marks a column or key changed since the table was saved.
    /// </summary>
    public static Color Changed { get; } = Color.FromArgb(230, 145, 0);

    /// <summary>
    /// Gets the color that marks a problem.
    /// </summary>
    public static Color Problem { get; } = Color.FromArgb(200, 40, 40);

    /// <summary>
    /// Gets the color of the primary key icon.
    /// </summary>
    public static Color KeyColor { get; } = Color.FromArgb(214, 160, 0);
    #endregion

    #region Public Methods / Functions
    /// <summary>
    /// Draws the primary key icon.
    /// </summary>
    /// <param name="graphics">The surface to draw on.</param>
    /// <param name="bounds">The area the icon fills.</param>
    /// <param name="color">The color of the icon.</param>
    public static void DrawKey(Graphics graphics, Rectangle bounds, Color color)
    {
        SmoothingMode saved = graphics.SmoothingMode;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        int size = Math.Min(bounds.Width, bounds.Height);
        float unit = size / 16F;
        float left = bounds.Left + ((bounds.Width - size) / 2F);
        float top = bounds.Top + ((bounds.Height - size) / 2F);
        using var pen = new Pen(color, Math.Max(1.4F, unit * 1.6F)) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        graphics.DrawEllipse(pen, left + (2 * unit), top + (2 * unit), 6 * unit, 6 * unit);
        graphics.DrawLine(pen, left + (7 * unit), top + (7 * unit), left + (14 * unit), top + (14 * unit));
        graphics.DrawLine(pen, left + (11 * unit), top + (11 * unit), left + (13 * unit), top + (9 * unit));
        graphics.DrawLine(pen, left + (13.5F * unit), top + (13.5F * unit), left + (15 * unit), top + (12 * unit));
        graphics.SmoothingMode = saved;
    }

    /// <summary>
    /// Makes an icon of the primary key.
    /// </summary>
    /// <param name="color">The color of the icon.</param>
    /// <returns>The image; the caller owns it.</returns>
    public static Bitmap KeyImage(Color color)
    {
        var image = new Bitmap(16, 16);
        using Graphics graphics = Graphics.FromImage(image);
        DrawKey(graphics, new Rectangle(0, 0, 16, 16), color);
        return image;
    }

    /// <summary>
    /// Makes an icon from a glyph of the icon font.
    /// </summary>
    /// <param name="glyph">The glyph's character.</param>
    /// <param name="color">The color of the icon.</param>
    /// <returns>The image; the caller owns it.</returns>
    public static Bitmap GlyphImage(string glyph, Color color)
    {
        var image = new Bitmap(16, 16);
        using Graphics graphics = Graphics.FromImage(image);
        graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        using var font = new Font(GlyphFontName, 11F, GraphicsUnit.Point);
        using var brush = new SolidBrush(color);
        using var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        graphics.DrawString(glyph, font, brush, new RectangleF(0, 0, 16, 16), format);
        return image;
    }

    /// <summary>
    /// Gives a text box or combo box the main window's modern look.
    /// </summary>
    /// <param name="control">The control.</param>
    public static void Style(Control control)
    {
        control.Font = TextFont;
        control.VisualStylesMode = VisualStylesMode.Latest;
    }
    #endregion
}
