using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace NetDb.Management.Studio.Controls;

/// <summary>A panel with simulated glass reflections over a vertical gradient.</summary>
public class GlassPanel : Panel
{
    private Color _gradientStart = Color.FromArgb(23, 58, 96);
    private Color _gradientEnd = Color.FromArgb(7, 24, 43);
    private Color _glassHighlightColor = Color.White;
    private int _glassHighlightStrength = 85;

    /// <summary>Initializes a double-buffered glass panel.</summary>
    public GlassPanel()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
    }

    /// <summary>Gets or sets the color at the top of the gradient.</summary>
    [Category("Glass Appearance")]
    [DefaultValue(typeof(Color), "23, 58, 96")]
    public Color GradientStart
    {
        get => _gradientStart;
        set
        {
            if (_gradientStart == value)
            {
                return;
            }

            _gradientStart = value;
            Invalidate();
        }
    }

    /// <summary>Gets or sets the color at the bottom of the gradient.</summary>
    [Category("Glass Appearance")]
    [DefaultValue(typeof(Color), "7, 24, 43")]
    public Color GradientEnd
    {
        get => _gradientEnd;
        set
        {
            if (_gradientEnd == value)
            {
                return;
            }

            _gradientEnd = value;
            Invalidate();
        }
    }

    /// <summary>Gets or sets the color of the glass reflections and rim.</summary>
    [Category("Glass Appearance")]
    [DefaultValue(typeof(Color), "White")]
    public Color GlassHighlightColor
    {
        get => _glassHighlightColor;
        set
        {
            if (_glassHighlightColor == value)
            {
                return;
            }

            _glassHighlightColor = value;
            Invalidate();
        }
    }

    /// <summary>Gets or sets the glass reflection strength, clamped from 0 to 255. Zero disables the reflections and rim.</summary>
    [Category("Glass Appearance")]
    [DefaultValue(85)]
    public int GlassHighlightStrength
    {
        get => _glassHighlightStrength;
        set
        {
            int strength = Math.Clamp(value, 0, 255);
            if (_glassHighlightStrength == strength)
            {
                return;
            }

            _glassHighlightStrength = strength;
            Invalidate();
        }
    }

    /// <inheritdoc/>
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        Rectangle bounds = ClientRectangle;
        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            return;
        }

        if (_gradientStart.A < 255 || _gradientEnd.A < 255)
        {
            GraphicsState state = e.Graphics.Save();
            try
            {
                base.OnPaintBackground(e);
            }
            finally
            {
                e.Graphics.Restore(state);
            }
        }

        using var background = new LinearGradientBrush(
            bounds, _gradientStart, _gradientEnd, LinearGradientMode.Vertical);
        e.Graphics.FillRectangle(background, bounds);

        int strength = _glassHighlightStrength;
        if (strength == 0)
        {
            return;
        }

        int glossHeight = Math.Max(1, (int)(bounds.Height * 0.52));
        var glossBounds = new Rectangle(bounds.X, bounds.Y, bounds.Width, glossHeight);
        using var gloss = new LinearGradientBrush(
            glossBounds, Color.Transparent, Color.Transparent, LinearGradientMode.Vertical);
        gloss.InterpolationColors = new ColorBlend
        {
            Colors =
            [
                Color.FromArgb(strength, _glassHighlightColor),
                Color.FromArgb(strength * 65 / 100, _glassHighlightColor),
                Color.FromArgb(strength * 35 / 100, _glassHighlightColor)
            ],
            Positions = [0f, 0.45f, 1f]
        };
        e.Graphics.FillRectangle(gloss, glossBounds);

        int bounceHeight = Math.Max(1, (int)(bounds.Height * 0.32));
        var bounceBounds = new Rectangle(bounds.Left, bounds.Bottom - bounceHeight, bounds.Width, bounceHeight);
        using var bounce = new LinearGradientBrush(
            bounceBounds, Color.FromArgb(0, _glassHighlightColor),
            Color.FromArgb(strength * 35 / 100, _glassHighlightColor), LinearGradientMode.Vertical);
        e.Graphics.FillRectangle(bounce, bounceBounds);

        int right = bounds.Right - 1;
        int bottom = bounds.Bottom - 1;
        using var rim = new Pen(Color.FromArgb(Math.Min(255, strength * 3 / 2), _glassHighlightColor));
        e.Graphics.DrawLine(rim, bounds.Left, bounds.Top, right, bounds.Top);
        if (bounds.Height > 1)
        {
            using var sideRim = new Pen(Color.FromArgb(strength / 3, _glassHighlightColor));
            e.Graphics.DrawLine(sideRim, bounds.Left, bounds.Top + 1, bounds.Left, bottom);
            if (bounds.Width > 1)
            {
                e.Graphics.DrawLine(sideRim, right, bounds.Top + 1, right, bottom);
            }

            using var bottomRim = new Pen(Color.FromArgb(strength * 2 / 3, _glassHighlightColor));
            e.Graphics.DrawLine(bottomRim, bounds.Left, bottom, right, bottom);
        }
    }
}
