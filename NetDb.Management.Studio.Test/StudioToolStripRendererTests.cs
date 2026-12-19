using System.Data;
using System.Reflection;
using System.Runtime.ExceptionServices;
using NetDb.Management.Studio.Controls;
using NetDb.Management.Studio.MainUI;
using NetDb.Management.Studio.TableData;
using NetDb.Management.Studio.TableDesigner;
using Provident.Foundations.NetDb;

namespace NetDb.Management.Studio.Test;

public sealed class StudioToolStripRendererTests
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

    [Fact]
    public void Gradient_UsesSystemPaletteAndPreservesTextContrast()
    {
        using Bitmap bitmap = new Bitmap(24, 40);
        using Graphics graphics = Graphics.FromImage(bitmap);
        StudioToolStripRenderer.PaintGradient(graphics, new Rectangle(0, 0, 24, 40),
            Color.FromArgb(240, 240, 240), Color.White, Color.FromArgb(0, 90, 180), Color.Black);
        Color top = bitmap.GetPixel(12, 0);
        Color bottom = bitmap.GetPixel(12, 39);
        Assert.NotEqual(top, bottom);
        Assert.True(Contrast(top, Color.Black) >= 4.5);
        Assert.True(Contrast(bottom, Color.Black) >= 4.5);
    }

    [Fact]
    public void Gradient_FallsBackWhenTintWouldReduceTextContrast()
    {
        using Bitmap bitmap = new Bitmap(4, 8);
        using Graphics graphics = Graphics.FromImage(bitmap);
        Color control = Color.White;
        StudioToolStripRenderer.PaintGradient(graphics, new Rectangle(0, 0, 4, 8),
            control, Color.Black, Color.Black, Color.FromArgb(110, 110, 110));
        Assert.Equal(control.ToArgb(), bitmap.GetPixel(2, 0).ToArgb());
        Assert.Equal(control.ToArgb(), bitmap.GetPixel(2, 7).ToArgb());
        StudioToolStripRenderer.PaintGradient(graphics, Rectangle.Empty, control, Color.Black, Color.Black, Color.Black);
    }

    [Fact]
    public void MenuAndDocumentToolbars_UseSharedRendererWithoutChangingCommands()
    {
        RunOnUiThread(() =>
        {
            using MainDialog main = new MainDialog();
            using Database db = new Database();
            db.Execute("CREATE TABLE T (Id INT PRIMARY KEY)");
            using QueryDocumentDialog query = new QueryDocumentDialog();
            using TableDataDialog data = new TableDataDialog(db, "T", false, 200);
            using TableDesignerDialog designer = new TableDesignerDialog(db, TableDesignLoader.Load(db, "T"), () => { });
            Assert.Same(StudioToolStripRenderer.Instance, Field<ToolStrip>(main, "MainMenu").Renderer);
            Assert.Same(StudioToolStripRenderer.Instance, Field<ToolStrip>(main, "MainToolbar").Renderer);
            Assert.Same(StudioToolStripRenderer.Instance, Field<ToolStrip>(query, "QueryEditorMenu").Renderer);
            Assert.Same(StudioToolStripRenderer.Instance, Field<ToolStrip>(data, "_toolbar").Renderer);
            Assert.Same(StudioToolStripRenderer.Instance, Field<ToolStrip>(designer, "_toolbar").Renderer);
            using Bitmap bitmap = new Bitmap(200, 30);
            using Graphics graphics = Graphics.FromImage(bitmap);
            var strip = Field<ToolStrip>(main, "MainToolbar");
            strip.Size = new Size(200, 30);
            StudioToolStripRenderer.Instance.DrawToolStripBackground(new ToolStripRenderEventArgs(graphics, strip));
            Assert.NotEqual(0, bitmap.GetPixel(10, 10).A);
        });
    }

    private static double Contrast(Color a, Color b)
    {
        static double Luminance(Color color)
        {
            static double Channel(byte c)
            {
                double value = c / 255.0;
                return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
            }
            return (0.2126 * Channel(color.R)) + (0.7152 * Channel(color.G)) + (0.0722 * Channel(color.B));
        }
        double first = Luminance(a);
        double second = Luminance(b);
        return (Math.Max(first, second) + 0.05) / (Math.Min(first, second) + 0.05);
    }

    private static T Field<T>(object instance, string name) =>
        (T)instance.GetType().GetField(name, Private)!.GetValue(instance)!;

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
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error is not null)
        {
            ExceptionDispatchInfo.Capture(error).Throw();
        }
    }
}
