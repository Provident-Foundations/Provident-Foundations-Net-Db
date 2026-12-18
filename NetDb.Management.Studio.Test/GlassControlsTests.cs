using System.Drawing.Drawing2D;
using System.Runtime.ExceptionServices;
using NetDb.Management.Studio.Controls;
using Provident.Foundations.WinForms.Controls;
using GlassPanel = NetDb.Management.Studio.Controls.GlassPanel;

namespace NetDb.Management.Studio.Test;

public sealed class GlassControlsTests
{
    [Fact]
    public void Button_PaintsSmallFacesAndRestoresGraphicsState()
    {
        RunOnUiThread(() =>
        {
            using var button = new TestGlassButton { ShadowSize = 0, PressDepth = 0 };
            foreach (Size size in new[] { new Size(1, 1), new Size(2, 2), new Size(2, 8), new Size(8, 2), new Size(40, 20) })
            {
                button.Size = size;
                using var bitmap = new Bitmap(size.Width, size.Height);
                using Graphics graphics = Graphics.FromImage(bitmap);
                graphics.SmoothingMode = SmoothingMode.None;
                graphics.PixelOffsetMode = PixelOffsetMode.None;
                graphics.CompositingQuality = CompositingQuality.Default;
                using var args = new PaintEventArgs(graphics, button.ClientRectangle);

                button.PaintFace(args);

                Assert.Equal(SmoothingMode.None, graphics.SmoothingMode);
                Assert.Equal(PixelOffsetMode.None, graphics.PixelOffsetMode);
                Assert.Equal(CompositingQuality.Default, graphics.CompositingQuality);
            }
        });
    }

    [Fact]
    public void Button_RejectsNonFiniteAnglesWithoutChangingTheCurrentValue()
    {
        RunOnUiThread(() =>
        {
            using var button = new GlassButton { GradientAngle = 450f };
            Assert.Equal(90f, button.GradientAngle);
            Assert.Throws<ArgumentOutOfRangeException>(() => button.GradientAngle = float.NaN);
            Assert.Throws<ArgumentOutOfRangeException>(() => button.GradientAngle = float.PositiveInfinity);
            Assert.Throws<ArgumentOutOfRangeException>(() => button.GradientAngle = float.NegativeInfinity);
            Assert.Equal(90f, button.GradientAngle);
        });
    }

    [Fact]
    public void Button_DrawToBitmapCompositesTranslucentFaceOverParent()
    {
        RunOnUiThread(() =>
        {
            using var parent = new Form
            {
                BackColor = Color.Blue,
                ClientSize = new Size(100, 40),
                StartPosition = FormStartPosition.Manual,
                Location = new Point(-12000, 100),
                ShowInTaskbar = false
            };
            using var button = new GlassButton
            {
                Size = parent.ClientSize,
                Text = string.Empty,
                ShadowSize = 0,
                PressDepth = 0,
                CornerRadius = 0,
                GlassHighlightStrength = 0,
                GradientColor1 = Color.FromArgb(128, Color.Red),
                GradientColor2 = Color.FromArgb(128, Color.Red)
            };
            parent.Controls.Add(button);
            parent.Show();
            Application.DoEvents();
            using var bitmap = new Bitmap(button.Width, button.Height);
            button.DrawToBitmap(bitmap, button.ClientRectangle);
            Color pixel = bitmap.GetPixel(50, 20);

            Assert.Equal(255, pixel.A);
            Assert.InRange(pixel.R, 186, 190);
            Assert.InRange(pixel.G, 0, 6);
            Assert.InRange(pixel.B, 186, 190);
        });
    }

    [Fact]
    public void Panel_GradientChangesInvalidateAndChangeThePaintedBackground()
    {
        RunOnUiThread(() =>
        {
            using var panel = new TestGlassPanel { Size = new Size(40, 100), GlassHighlightStrength = 0 };
            _ = panel.Handle;
            using Bitmap before = PaintBackground(panel);
            int invalidations = 0;
            panel.Invalidated += (_, _) => invalidations++;

            panel.GradientStart = Color.Red;
            panel.GradientEnd = Color.Red;
            Assert.Equal(2, invalidations);
            panel.GradientEnd = Color.Red;
            Assert.Equal(2, invalidations);

            using Bitmap after = PaintBackground(panel);
            Assert.NotEqual(before.GetPixel(20, 70).ToArgb(), after.GetPixel(20, 70).ToArgb());
            Assert.Equal(Color.Red.ToArgb(), after.GetPixel(20, 70).ToArgb());
        });
    }

    [Fact]
    public void Panel_TranslucentGradientCompositesOverItsBackground()
    {
        RunOnUiThread(() =>
        {
            using var panel = new TestGlassPanel
            {
                Size = new Size(40, 100),
                BackColor = Color.Blue,
                GlassHighlightStrength = 0,
                GradientStart = Color.FromArgb(128, Color.Red),
                GradientEnd = Color.FromArgb(128, Color.Red)
            };
            _ = panel.Handle;
            using Bitmap bitmap = PaintBackground(panel);
            Color pixel = bitmap.GetPixel(20, 70);

            Assert.Equal(255, pixel.A);
            Assert.InRange(pixel.R, 125, 130);
            Assert.Equal(0, pixel.G);
            Assert.InRange(pixel.B, 125, 130);
        });
    }

    [Fact]
    public void Panel_DefaultGlassHasUpperGlossLowerReflectionAndRim()
    {
        RunOnUiThread(() =>
        {
            using var panel = new TestGlassPanel
            {
                Size = new Size(935, 115),
                GradientStart = Color.FromArgb(23, 58, 96),
                GradientEnd = Color.FromArgb(8, 28, 52)
            };
            using Bitmap glass = PaintBackground(panel);
            panel.GlassHighlightStrength = 0;
            using Bitmap flat = PaintBackground(panel);
            int x = panel.Width / 2;

            Assert.True(glass.GetPixel(x, 15).R - flat.GetPixel(x, 15).R >= 40);
            Assert.True(glass.GetPixel(x, 59).R - flat.GetPixel(x, 59).R <= 2);
            Assert.True(glass.GetPixel(x, 105).R - flat.GetPixel(x, 105).R >= 14);
            Assert.True(glass.GetPixel(x, 0).R > glass.GetPixel(x, 1).R);
            Assert.True(glass.GetPixel(0, 75).R > glass.GetPixel(1, 75).R);

            static double Linear(byte value)
            {
                double channel = value / 255.0;
                return channel <= 0.04045 ? channel / 12.92 : Math.Pow((channel + 0.055) / 1.055, 2.4);
            }
            for (int y = 6; y < 54; y++)
            {
                Color pixel = glass.GetPixel(x, y);
                double luminance = 0.2126 * Linear(pixel.R) + 0.7152 * Linear(pixel.G) + 0.0722 * Linear(pixel.B);
                Assert.True(1.05 / (luminance + 0.05) >= 4.5, $"Insufficient white-text contrast at y={y}.");
            }

            string? snapshot = Environment.GetEnvironmentVariable("NETDB_GLASS_PANEL_SNAPSHOT");
            if (!string.IsNullOrEmpty(snapshot)) glass.Save(snapshot);
        });
    }

    [Fact]
    public void Panel_HighlightSettingsInvalidateAndChangeTheRendering()
    {
        RunOnUiThread(() =>
        {
            using var panel = new TestGlassPanel { Size = new Size(100, 100) };
            _ = panel.Handle;
            using Bitmap white = PaintBackground(panel);
            int invalidations = 0;
            panel.Invalidated += (_, _) => invalidations++;
            panel.GlassHighlightColor = Color.Red;
            panel.GlassHighlightStrength = 255;
            Assert.Equal(2, invalidations);
            using Bitmap red = PaintBackground(panel);
            Assert.True(red.GetPixel(50, 20).R > white.GetPixel(50, 20).R);
            Assert.True(red.GetPixel(50, 20).G < white.GetPixel(50, 20).G);
            panel.GlassHighlightStrength = -1;
            Assert.Equal(0, panel.GlassHighlightStrength);
            panel.GlassHighlightStrength = 300;
            Assert.Equal(255, panel.GlassHighlightStrength);
        });
    }

    [Fact]
    public void AboutDialog_HeaderShowsGlassBehindTransparentLabels()
    {
        RunOnUiThread(() =>
        {
            using var dialog = new AboutDialog
            {
                StartPosition = FormStartPosition.Manual,
                Location = new Point(-12000, 100),
                ShowInTaskbar = false
            };
            dialog.Show();
            Application.DoEvents();
            GlassPanel header = Assert.IsType<GlassPanel>(Assert.Single(dialog.Controls.Find("HeaderPanel", true)));
            Label label = Assert.IsType<Label>(Assert.Single(header.Controls.Find("ApplicationNameLabel", false)));
            Assert.Equal(Color.Transparent, label.BackColor);
            using var actual = new Bitmap(header.ClientSize.Width, header.ClientSize.Height);
            header.DrawToBitmap(actual, header.ClientRectangle);
            using var background = new TestGlassPanel
            {
                Size = header.ClientSize,
                GradientStart = header.GradientStart,
                GradientEnd = header.GradientEnd,
                GlassHighlightColor = header.GlassHighlightColor,
                GlassHighlightStrength = header.GlassHighlightStrength
            };
            using Bitmap expected = PaintBackground(background);
            Point sample = new(label.Right - 50, label.Top + label.Height / 2);
            Assert.Equal(expected.GetPixel(sample.X, sample.Y).ToArgb(), actual.GetPixel(sample.X, sample.Y).ToArgb());

            string? snapshot = Environment.GetEnvironmentVariable("NETDB_ABOUT_HEADER_SNAPSHOT");
            if (!string.IsNullOrEmpty(snapshot)) actual.Save(snapshot);
        });
    }

    [Fact]
    public void ImportDialog_UsesConfiguredSharedGlassPanel()
    {
        RunOnUiThread(() =>
        {
            using var dialog = new MainUI.ImportDialog();
            var panel = Assert.IsType<Provident.Foundations.WinForms.Controls.GlassPanel>(
                Assert.Single(dialog.Controls.Find("rgGlassButton1", true)));
            Assert.Equal(Color.FromArgb(56, 189, 248), panel.GradientStart);
            Assert.Equal(Color.FromArgb(37, 99, 235), panel.GradientEnd);
            Assert.Equal(22, panel.CornerRadius);
            Assert.Equal("rgGlassButton1", panel.Text);
        });
    }

    [Fact]
    public void Panel_PaintsTinyAndBorderedClientAreas()
    {
        RunOnUiThread(() =>
        {
            using var panel = new TestGlassPanel();
            foreach (Size size in new[] { new Size(1, 1), new Size(2, 2), new Size(30, 20) })
            {
                panel.Size = size;
                using Bitmap bitmap = PaintBackground(panel);
                Assert.NotEqual(0, bitmap.GetPixel(0, 0).A);
            }
            panel.Size = new Size(30, 20);
            panel.BorderStyle = BorderStyle.Fixed3D;
            using Bitmap bordered = PaintBackground(panel);
            Assert.NotEqual(0, bordered.GetPixel(panel.ClientSize.Width - 1, panel.ClientSize.Height - 1).A);
        });
    }

    private static Bitmap PaintBackground(TestGlassPanel panel)
    {
        Bitmap bitmap = new(panel.ClientSize.Width, panel.ClientSize.Height);
        using Graphics graphics = Graphics.FromImage(bitmap);
        using var args = new PaintEventArgs(graphics, panel.ClientRectangle);
        panel.PaintBackground(args);
        return bitmap;
    }

    private static void RunOnUiThread(Action action)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try { action(); }
            catch (Exception ex) { error = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(10)), "The STA test thread did not complete.");
        if (error is not null) ExceptionDispatchInfo.Capture(error).Throw();
    }

    private sealed class TestGlassButton : GlassButton
    {
        public void PaintFace(PaintEventArgs e) => OnPaint(e);
    }

    private sealed class TestGlassPanel : GlassPanel
    {
        public void PaintBackground(PaintEventArgs e) => OnPaintBackground(e);
    }
}
