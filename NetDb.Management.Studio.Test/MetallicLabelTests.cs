using System.Drawing.Drawing2D;
using System.Runtime.ExceptionServices;
using Provident.Foundations.WinForms.Controls;

namespace NetDb.Management.Studio.Test;

public sealed class MetallicLabelTests
{
    [Theory]
    [InlineData(ContentAlignment.TopLeft, 0, 0)]
    [InlineData(ContentAlignment.TopCenter, 1, 0)]
    [InlineData(ContentAlignment.TopRight, 2, 0)]
    [InlineData(ContentAlignment.MiddleLeft, 0, 1)]
    [InlineData(ContentAlignment.MiddleCenter, 1, 1)]
    [InlineData(ContentAlignment.MiddleRight, 2, 1)]
    [InlineData(ContentAlignment.BottomLeft, 0, 2)]
    [InlineData(ContentAlignment.BottomCenter, 1, 2)]
    [InlineData(ContentAlignment.BottomRight, 2, 2)]
    public void TextAlignPositionsTextInRequestedRegion(ContentAlignment alignment, int column, int row)
    {
        RunOnUiThread(() =>
        {
            using Font font = new Font("Arial", 20, FontStyle.Bold);
            using var label = new MetallicLabel
            {
                Size = new Size(360, 180),
                Font = font,
                Text = "Text",
                BackColor = Color.Navy,
                TextAlign = alignment,
                ShadowEnabled = false
            };
            using Bitmap bitmap = Render(label);
            Rectangle bounds = FindTextBounds(bitmap, Color.Navy);
            Assert.False(bounds.IsEmpty, "Expected visible text.");
            Assert.Equal(column, (bounds.Left + bounds.Right) * 3 / (2 * bitmap.Width));
            Assert.Equal(row, (bounds.Top + bounds.Bottom) * 3 / (2 * bitmap.Height));
        });
    }

    [Fact]
    public void TextAlignChangesInvalidateAndRightToLeftMirrorsHorizontalAlignment()
    {
        RunOnUiThread(() =>
        {
            using Font font = new Font("Arial", 20, FontStyle.Bold);
            using var label = new MetallicLabel
            {
                Size = new Size(360, 180),
                Font = font,
                Text = "Text",
                BackColor = Color.Navy,
                TextAlign = ContentAlignment.MiddleLeft,
                ShadowEnabled = false
            };
            _ = label.Handle;
            using Bitmap left = Render(label);
            int invalidations = 0;
            label.Invalidated += (_, _) => invalidations++;
            label.TextAlign = ContentAlignment.MiddleRight;
            Assert.True(invalidations > 0);
            using Bitmap right = Render(label);
            Assert.True(FindTextBounds(left, Color.Navy).Left < 100);
            Assert.True(FindTextBounds(right, Color.Navy).Left > 240);
            label.RightToLeft = RightToLeft.Yes;
            using Bitmap mirrored = Render(label);
            Assert.True(FindTextBounds(mirrored, Color.Navy).Left < 100);
        });
    }

    [Fact]
    public void TextAlignUsesPaddingAndDefaultsToTopLeft()
    {
        RunOnUiThread(() =>
        {
            using Font font = new Font("Arial", 20, FontStyle.Bold);
            using var label = new MetallicLabel
            {
                Size = new Size(360, 180),
                Font = font,
                Text = "Text",
                BackColor = Color.Navy,
                ShadowEnabled = false
            };
            Assert.Equal(ContentAlignment.TopLeft, label.TextAlign);
            using Bitmap unpadded = Render(label);
            label.Padding = new Padding(45, 30, 20, 10);
            using Bitmap padded = Render(label);
            Rectangle original = FindTextBounds(unpadded, Color.Navy);
            Rectangle shifted = FindTextBounds(padded, Color.Navy);
            Assert.InRange(shifted.Left - original.Left, 44, 46);
            Assert.InRange(shifted.Top - original.Top, 29, 31);
            label.Padding = new Padding(200, 100, 200, 100);
            using Bitmap noSpace = Render(label);
            Assert.True(FindTextBounds(noSpace, Color.Navy).IsEmpty);
        });
    }

    [Fact]
    public void TextAlignWorksWithDirectRenderingForLargeControls()
    {
        RunOnUiThread(() =>
        {
            using Font font = new Font("Arial", 20, FontStyle.Bold);
            using TestMetallicLabel label = new TestMetallicLabel
            {
                Size = new Size(1500, 1400),
                Font = font,
                Text = "Text",
                TextAlign = ContentAlignment.BottomRight,
                ShadowEnabled = false
            };
            using Bitmap bitmap = RenderText(label, 96);
            Rectangle bounds = FindTextBounds(bitmap, Color.White);
            Assert.False(bounds.IsEmpty, "Expected visible text.");
            Assert.True(bounds.Left > 1300);
            Assert.True(bounds.Top > 1200);
        });
    }

    [Fact]
    public void TextRendersWithMultipleMetallicTonesAndChangingForeColorChangesTheFill()
    {
        RunOnUiThread(() =>
        {
            using Font font = new Font("Arial", 32, FontStyle.Bold);
            using var label = new MetallicLabel
            {
                Size = new Size(280, 100),
                Font = font,
                Text = "Metal",
                BackColor = Color.Navy
            };
            using Bitmap silver = Render(label);
            HashSet<int> colors = new HashSet<int>();
            for (int y = 0; y < silver.Height; y++)
            {
                for (int x = 0; x < silver.Width; x++)
                {
                    if (silver.GetPixel(x, y).ToArgb() != Color.Navy.ToArgb())
                    {
                        colors.Add(silver.GetPixel(x, y).ToArgb());
                    }
                }
            }

            Assert.True(colors.Count > 20, "Expected antialiased metallic text with multiple tones.");

            label.ForeColor = Color.Gold;
            using Bitmap gold = Render(label);
            int changed = 0;
            for (int y = 0; y < gold.Height; y++)
            {
                for (int x = 0; x < gold.Width; x++)
                {
                    if (silver.GetPixel(x, y).ToArgb() != gold.GetPixel(x, y).ToArgb())
                    {
                        changed++;
                    }
                }
            }

            Assert.True(changed > 100, "Changing the midtone should change the painted text.");
        });
    }

    [Fact]
    public void GradientStopsAndDirectionsChangeRenderingAndInvalidate()
    {
        RunOnUiThread(() =>
        {
            using Font font = new Font("Arial", 32, FontStyle.Bold);
            using var label = new MetallicLabel { Size = new Size(280, 100), Font = font, Text = "Metal", BackColor = Color.Navy };
            _ = label.Handle;
            int invalidations = 0;
            label.Invalidated += (_, _) => invalidations++;
            Action[] changes =
            [
                () => label.GradientStartColor = Color.Red,
                () => label.GradientMidColor = Color.Lime,
                () => label.GradientDarkColor = Color.Blue,
                () => label.GradientEndColor = Color.Yellow,
                () => label.GradientDirection = LinearGradientMode.Horizontal,
                () => label.GradientDirection = LinearGradientMode.ForwardDiagonal,
                () => label.GradientDirection = LinearGradientMode.BackwardDiagonal
            ];
            foreach (Action change in changes)
            {
                using Bitmap before = Render(label);
                int previous = invalidations;
                change();
                Assert.True(invalidations > previous);
                using Bitmap after = Render(label);
                Assert.True(CountDifferentPixels(before, after) > 20);
            }
            Assert.Equal(Color.Lime, label.ForeColor);
            Assert.Throws<System.ComponentModel.InvalidEnumArgumentException>(() => label.GradientDirection = (LinearGradientMode)99);
            Assert.Equal(LinearGradientMode.BackwardDiagonal, label.GradientDirection);
        });
    }

    [Fact]
    public void ShadowCanBeDisabledAndItsSizeControlsSoftEdge()
    {
        RunOnUiThread(() =>
        {
            using Font font = new Font("Arial", 32, FontStyle.Bold);
            using var label = new MetallicLabel { Size = new Size(280, 100), Font = font, Text = "Metal", BackColor = Color.White };
            using Bitmap sharp = Render(label);
            label.ShadowEnabled = false;
            using Bitmap none = Render(label);
            Assert.True(CountDifferentPixels(sharp, none) > 50);
            int invalidations = 0;
            label.Invalidated += (_, _) => invalidations++;
            label.ShadowSize = 10;
            Assert.True(invalidations > 0);
            using Bitmap disabledWithSize = Render(label);
            Assert.Equal(0, CountDifferentPixels(none, disabledWithSize));
            label.ShadowEnabled = true;
            using Bitmap soft = Render(label);
            Assert.True(CountDifferentPixels(sharp, soft) > 50);
            label.ShadowSize = -1;
            Assert.Equal(0, label.ShadowSize);
            label.ShadowSize = 50;
            Assert.Equal(20, label.ShadowSize);
        });
    }

    [Fact]
    public void LargerShadowBlursTheSilhouetteAndExtendsBeyondTheSharpShadow()
    {
        RunOnUiThread(() =>
        {
            using Font font = new Font("Arial", 42, FontStyle.Bold);
            using var label = new MetallicLabel
            {
                Size = new Size(420, 180),
                Font = font,
                Text = "M",
                BackColor = Color.White,
                GradientStartColor = Color.White,
                GradientMidColor = Color.White,
                GradientDarkColor = Color.White,
                GradientEndColor = Color.White
            };
            label.ShadowEnabled = false;
            using Bitmap none = Render(label);
            label.ShadowEnabled = true;
            label.ShadowSize = 0;
            using Bitmap sharp = Render(label);
            label.ShadowSize = 14;
            using Bitmap soft = Render(label);

            int softerCore = 0;
            int expanded = 0;
            for (int y = 0; y < none.Height; y++)
            {
                for (int x = 0; x < none.Width; x++)
                {
                    Color original = none.GetPixel(x, y);
                    if (original.R < 250 || original.G < 250 || original.B < 250)
                    {
                        continue;
                    }

                    int hardDarkness = original.R - sharp.GetPixel(x, y).R;
                    int softDarkness = original.R - soft.GetPixel(x, y).R;
                    if (hardDarkness >= 30 && softDarkness + 10 < hardDarkness)
                    {
                        softerCore++;
                    }

                    if (hardDarkness <= 1 && softDarkness >= 3)
                    {
                        expanded++;
                    }
                }
            }

            Assert.True(softerCore > 20, $"The original shadow silhouette remains sharp: {softerCore} softened pixels.");
            Assert.True(expanded > 100, $"Expected the blur to spread outside the sharp shadow: {expanded} pixels.");
        });
    }

    [Theory]
    [InlineData(96, false)]
    [InlineData(144, false)]
    [InlineData(96, true)]
    [InlineData(144, true)]
    public void LargerShadowSpreadsFurtherAtEachDpiAndRenderingScale(int dpi, bool largeControl)
    {
        RunOnUiThread(() =>
        {
            using Font font = new Font("Arial", 42, FontStyle.Bold);
            using TestMetallicLabel label = new TestMetallicLabel
            {
                Size = largeControl ? new Size(1500, 1400) : new Size(420, 180),
                Font = font,
                Text = "M",
                TextAlign = ContentAlignment.MiddleCenter,
                GradientStartColor = Color.White,
                GradientMidColor = Color.White,
                GradientDarkColor = Color.White,
                GradientEndColor = Color.White
            };
            label.ShadowEnabled = false;
            using Bitmap none = RenderText(label, dpi);
            label.ShadowEnabled = true;
            label.ShadowSize = 4;
            using Bitmap small = RenderText(label, dpi);
            label.ShadowSize = 14;
            using Bitmap large = RenderText(label, dpi);

            int expanded = 0;
            int centerX = label.Width / 2;
            int centerY = label.Height / 2;
            for (int y = Math.Max(0, centerY - 85); y < Math.Min(label.Height, centerY + 85); y++)
            {
                for (int x = Math.Max(0, centerX - 120); x < Math.Min(label.Width, centerX + 120); x++)
                {
                    int original = none.GetPixel(x, y).R;
                    if (original < 250)
                    {
                        continue;
                    }

                    int smallDarkness = original - small.GetPixel(x, y).R;
                    int largeDarkness = original - large.GetPixel(x, y).R;
                    if (smallDarkness <= 1 && largeDarkness >= 3)
                    {
                        expanded++;
                    }
                }
            }

            Assert.True(expanded > 50, $"Expected wider shadow at {dpi} DPI (direct: {largeControl}): {expanded} pixels.");
        });
    }

    [Fact]
    public void ShadowTilesMatchAnEquivalentClippedRendering()
    {
        RunOnUiThread(() =>
        {
            using Font font = new Font("Arial", 50, FontStyle.Bold);
            using TestMetallicLabel wide = new TestMetallicLabel { Size = new Size(1200, 160), Font = font, Text = new string('M', 30), TextAlign = ContentAlignment.MiddleCenter, ShadowSize = 14 };
            using TestMetallicLabel narrow = new TestMetallicLabel { Size = new Size(600, 160), Font = font, Text = wide.Text, TextAlign = ContentAlignment.MiddleCenter, ShadowSize = 14 };
            using Bitmap tiled = RenderText(wide, 96);
            using Bitmap clipped = RenderText(narrow, 96);
            int differences = 0;
            int painted = 0;
            for (int y = 0; y < 160; y++)
            {
                for (int x = 502; x <= 522; x++)
                {
                    Color first = tiled.GetPixel(x, y);
                    Color second = clipped.GetPixel(x - 300, y);
                    if (first.ToArgb() != Color.White.ToArgb())
                    {
                        painted++;
                    }

                    if (Math.Abs(first.R - second.R) > 2 || Math.Abs(first.G - second.G) > 2 || Math.Abs(first.B - second.B) > 2)
                    {
                        differences++;
                    }
                }
            }

            Assert.True(painted > 100, "Expected text and shadow around the tile boundary.");
            Assert.True(differences < 10, $"The tile boundary differs from the clipped reference at {differences} pixels.");
        });
    }

    [Fact]
    public void SupersampledTextHasSmoothPartiallyCoveredEdges()
    {
        RunOnUiThread(() =>
        {
            using Font font = new Font("Arial", 32, FontStyle.Bold);
            using TestMetallicLabel label = new TestMetallicLabel { Size = new Size(280, 100), Font = font, Text = "Metal", ShadowEnabled = false };
            using Bitmap bitmap = new Bitmap(280, 100);
            using Graphics graphics = Graphics.FromImage(bitmap);
            using PaintEventArgs args = new PaintEventArgs(graphics, label.ClientRectangle);
            label.PaintText(args);
            HashSet<byte> alphaValues = new HashSet<byte>();
            int partial = 0;
            for (int y = 0; y < bitmap.Height; y++)
            {
                for (int x = 0; x < bitmap.Width; x++)
                {
                    byte alpha = bitmap.GetPixel(x, y).A;
                    if (alpha > 0 && alpha < 255)
                    {
                        partial++;
                        alphaValues.Add(alpha);
                    }
                }
            }

            Assert.True(partial > 100, "Expected antialiased edge pixels.");
            Assert.True(alphaValues.Count > 50, "Expected many distinct edge coverage levels.");
        });
    }

    [Fact]
    public void EmptyAndWhitespaceTextAndSmallSizesPaintSafely()
    {
        RunOnUiThread(() =>
        {
            using TestMetallicLabel label = new TestMetallicLabel { ShadowSize = 20 };
            foreach (string text in new[] { string.Empty, " ", "A" })
            {
                foreach (Size size in new[] { Size.Empty, new Size(1, 1), new Size(10, 4), new Size(100, 40) })
                {
                    label.Text = text;
                    label.Size = size;
                    using Bitmap bitmap = new Bitmap(100, 40);
                    using Graphics graphics = Graphics.FromImage(bitmap);
                    using PaintEventArgs args = new PaintEventArgs(graphics, label.ClientRectangle);
                    label.PaintText(args);
                }
            }
        });
    }

    [Fact]
    public void PaintingRestoresGraphicsStateAtHighDpi()
    {
        RunOnUiThread(() =>
        {
            using TestMetallicLabel label = new TestMetallicLabel { Text = "Test", TextAlign = ContentAlignment.MiddleCenter, ShadowSize = 4 };
            foreach (Size size in new[] { new Size(200, 80), new Size(1500, 1400) })
            {
                label.Size = size;
                using Bitmap bitmap = new Bitmap(size.Width, size.Height);
                bitmap.SetResolution(144, 144);
                using Graphics graphics = Graphics.FromImage(bitmap);
                graphics.SmoothingMode = SmoothingMode.None;
                using PaintEventArgs args = new PaintEventArgs(graphics, label.ClientRectangle);
                label.PaintText(args);
                Assert.Equal(SmoothingMode.None, graphics.SmoothingMode);
                bool painted = false;
                for (int y = size.Height / 2 - 30; y < size.Height / 2 + 30; y++)
                {
                    for (int x = size.Width / 2 - 50; x < size.Width / 2 + 50; x++)
                    {
                        painted |= bitmap.GetPixel(x, y).A != 0;
                    }
                }

                Assert.True(painted, "Expected text to render at high DPI.");
            }
        });
    }

    [Fact]
    public void TransparentBackgroundRetainsTheParentAndDrawsTheText()
    {
        RunOnUiThread(() =>
        {
            using Form form = new Form
            {
                ClientSize = new Size(280, 100),
                BackColor = Color.Navy,
                StartPosition = FormStartPosition.Manual,
                Location = new Point(-12000, 100),
                ShowInTaskbar = false
            };
            using Font font = new Font("Arial", 32, FontStyle.Bold);
            using var label = new MetallicLabel
            {
                Size = form.ClientSize,
                Text = "Metal",
                Font = font,
                BackColor = Color.Transparent,
                ShadowSize = 8
            };
            form.Controls.Add(label);
            form.Show();
            Application.DoEvents();
            using Bitmap bitmap = Render(label);
            Assert.Equal(Color.Navy.ToArgb(), bitmap.GetPixel(2, 2).ToArgb());
            int changed = 0;
            for (int y = 0; y < bitmap.Height; y++)
            {
                for (int x = 0; x < bitmap.Width; x++)
                {
                    if (bitmap.GetPixel(x, y).ToArgb() != Color.Navy.ToArgb())
                    {
                        changed++;
                    }
                }
            }

            Assert.True(changed > 100, "The label should paint text over the parent's background.");
        });
    }

    private static Rectangle FindTextBounds(Bitmap bitmap, Color background)
    {
        int left = bitmap.Width;
        int top = bitmap.Height;
        int right = -1;
        int bottom = -1;
        for (int y = 0; y < bitmap.Height; y++)
        {
            for (int x = 0; x < bitmap.Width; x++)
            {
                if (bitmap.GetPixel(x, y).ToArgb() == background.ToArgb())
                {
                    continue;
                }

                left = Math.Min(left, x);
                top = Math.Min(top, y);
                right = Math.Max(right, x);
                bottom = Math.Max(bottom, y);
            }
        }
        return right < left ? Rectangle.Empty : Rectangle.FromLTRB(left, top, right + 1, bottom + 1);
    }

    private static Bitmap Render(Control control)
    {
        Bitmap bitmap = new Bitmap(control.Width, control.Height);
        control.DrawToBitmap(bitmap, control.ClientRectangle);
        return bitmap;
    }

    private static Bitmap RenderText(TestMetallicLabel label, int dpi)
    {
        Bitmap bitmap = new Bitmap(label.Width, label.Height);
        bitmap.SetResolution(dpi, dpi);
        using Graphics graphics = Graphics.FromImage(bitmap);
        graphics.Clear(Color.White);
        using PaintEventArgs args = new PaintEventArgs(graphics, label.ClientRectangle);
        label.PaintText(args);
        return bitmap;
    }

    private static int CountDifferentPixels(Bitmap first, Bitmap second)
    {
        int count = 0;
        for (int y = 0; y < first.Height; y++)
        {
            for (int x = 0; x < first.Width; x++)
            {
                if (first.GetPixel(x, y).ToArgb() != second.GetPixel(x, y).ToArgb())
                {
                    count++;
                }
            }
        }

        return count;
    }

    private static void RunOnUiThread(Action action)
    {
        Exception? error = null;
        Thread thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex) { error = ex; }
        })
        {
            IsBackground = true
        };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(10)), "The STA test thread did not complete.");
        if (error is not null)
        {
            ExceptionDispatchInfo.Capture(error).Throw();
        }
    }

    private sealed class TestMetallicLabel : MetallicLabel
    {
        public void PaintText(PaintEventArgs e) => OnPaint(e);
    }
}
