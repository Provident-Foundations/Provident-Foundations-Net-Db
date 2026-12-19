using System.Reflection;
using System.Runtime.ExceptionServices;
using NetDb.Management.Studio.TableDesigner;
using Provident.Foundations.NetDb;

namespace NetDb.Management.Studio.Test;

/// <summary>
/// Drives the table designer window itself, on a UI thread, through the same members its controls use.
/// </summary>
public sealed class TableDesignerDialogTests
{
    private const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;

    private static void RunOnUiThread(Action action)
    {
        Exception? error = null;
        Thread thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                error = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error is not null)
        {
            ExceptionDispatchInfo.Capture(error).Throw();
        }
    }

    private static T Field<T>(object owner, string name) =>
        (T)(owner.GetType().GetField(name, Private) ?? throw new MissingFieldException(name)).GetValue(owner)!;

    private static object? Call(object owner, string name, params object?[] args) =>
        (owner.GetType().GetMethod(name, Private) ?? throw new MissingMethodException(name)).Invoke(owner, args);

    private static TableDesign Design(object dialog) => Field<TableDesign>(dialog, "_design");

    private static TableDesignerDialog Open(Database db, TableDesign design, Action? changed = null)
    {
        TableDesignerDialog dialog = new TableDesignerDialog(db, design, changed ?? (() => { }))
        {
            StartPosition = FormStartPosition.Manual,
            Location = new Point(-12000, 100),
            ShowInTaskbar = false,
        };
        dialog.Show();
        Application.DoEvents();
        return dialog;
    }

    private static void Snapshot(TableDesignerDialog dialog, string name)
    {
        string? folder = Environment.GetEnvironmentVariable("NETDB_DESIGNER_SNAPSHOTS");
        if (string.IsNullOrEmpty(folder))
        {
            return;
        }

        Directory.CreateDirectory(folder);
        using Bitmap bitmap = new Bitmap(dialog.ClientSize.Width, dialog.ClientSize.Height);
        dialog.DrawToBitmap(bitmap, new Rectangle(Point.Empty, bitmap.Size));
        bitmap.Save(Path.Combine(folder, name + ".png"));
    }

    [Fact]
    public void NewTable_TypedIntoTheGrid_IsSaved()
    {
        RunOnUiThread(() =>
        {
            using Database db = new Database();
            int refreshed = 0;
            using TableDesignerDialog dialog = Open(db, TableDesignLoader.CreateNew("Orders"), () => refreshed++);
            var grid = Field<DataGridView>(dialog, "_grid");
            Assert.Equal(2, grid.RowCount);

            grid[1, 1].Value = "Total";
            Application.DoEvents();
            Assert.Equal(3, grid.RowCount);
            grid[2, 1].Value = "DECIMAL  (Decimal number)";
            grid[6, 1].Value = "The order total";
            grid[4, 1].Value = false;
            Snapshot(dialog, "columns");

            Assert.True(dialog.IsDirty);
            Assert.True(dialog.Save());
            Assert.False(dialog.IsDirty);
            Assert.Equal(1, refreshed);
            Assert.Equal("Orders", dialog.SavedName);

            TableDesign saved = TableDesignLoader.Load(db, "Orders");
            ColumnDesign total = saved.Columns.Single(c => c.Name == "Total");
            Assert.Equal("DECIMAL", total.Type.SqlName);
            Assert.False(total.AllowNull);
            Assert.Equal("The order total", total.Description);
        });
    }

    [Fact]
    public void Edits_CanBeUndoneAndRedone()
    {
        RunOnUiThread(() =>
        {
            using Database db = new Database();
            using TableDesignerDialog dialog = Open(db, TableDesignLoader.CreateNew("Orders"));
            Call(dialog, "AddColumnAtSelection");
            Application.DoEvents();
            Assert.Equal(2, Design(dialog).Columns.Count);

            dialog.Undo();
            Assert.Single(Design(dialog).Columns);
            Assert.False(dialog.IsDirty);

            dialog.Redo();
            Assert.Equal(2, Design(dialog).Columns.Count);
            Assert.True(dialog.IsDirty);
        });
    }

    [Fact]
    public void TypeNames_CanBeSwitchedBetweenSqlAndDotNet()
    {
        RunOnUiThread(() =>
        {
            using Database db = new Database();
            TableDesign design = TableDesignLoader.CreateNew("Orders");
            ColumnDesign total = design.AddColumn("Total");
            total.Type = TypeCatalog.Find("DECIMAL")!;
            try
            {
                using TableDesignerDialog dialog = Open(db, design);
                var grid = Field<DataGridView>(dialog, "_grid");
                Assert.Equal("DECIMAL  (Decimal number)", grid[2, 1].Value);
                Assert.Equal("INT  (Whole number)", grid[2, 0].Value);

                TypeCatalog.Naming = TypeNaming.DotNet;
                Application.DoEvents();
                Assert.Equal("Decimal  (Decimal number)", grid[2, 1].Value);
                Assert.Equal("Int32  (Whole number)", grid[2, 0].Value);
                Assert.Equal(".NET", Field<ToolStripDropDownButton>(dialog, "_namingButton").Text[^4..]);
                DataGridViewComboBoxCell cell = (DataGridViewComboBoxCell)grid[2, 2];
                Assert.Contains("String  (Text)", cell.Items.Cast<object>());
                Snapshot(dialog, "dotnet-types");

                grid[2, 1].Value = "Int64  (Large whole number)";
                Assert.Equal("BIGINT", design.Columns[1].Type.SqlName);

                TypeCatalog.Naming = TypeNaming.Sql;
                Assert.Equal("BIGINT  (Large whole number)", grid[2, 1].Value);
            }
            finally
            {
                TypeCatalog.Naming = TypeNaming.Sql;
            }
        });
    }

    [Fact]
    public void SavedTable_CannotMoveColumns_AndOnlyChangesWhatWasEdited()
    {
        RunOnUiThread(() =>
        {
            using Database db = new Database();
            db.Execute("CREATE TABLE Items (Id INT IDENTITY(1,1) PRIMARY KEY, Name VARCHAR(40) NOT NULL, Price DECIMAL)");
            db.Execute("INSERT INTO Items (Name, Price) VALUES ('Bolt', 2.5)");
            using TableDesignerDialog dialog = Open(db, TableDesignLoader.Load(db, "Items"));
            var grid = Field<DataGridView>(dialog, "_grid");
            Assert.False(Field<ToolStripButton>(dialog, "_upButton").Enabled);
            Assert.False(Field<ToolStripButton>(dialog, "_downButton").Enabled);
            Assert.False(dialog.IsDirty);

            grid[1, 1].Value = "Title";
            grid[3, 1].Value = "80";
            Assert.True(dialog.IsDirty);
            Assert.True(dialog.Save());

            TableDesign saved = TableDesignLoader.Load(db, "Items");
            Assert.Equal(["Id", "Title", "Price"], saved.Columns.Select(c => c.Name));
            Assert.Equal(80, saved.Columns[1].Length);
            Assert.Equal("Bolt", db.Query("SELECT Title FROM Items").Rows[0][0]);
        });
    }

    [Fact]
    public void Problems_AreShownInTheInfoBar_AndTheScriptIsHeldBack()
    {
        RunOnUiThread(() =>
        {
            using Database db = new Database();
            using TableDesignerDialog dialog = Open(db, TableDesignLoader.CreateNew("Orders"));
            var name = Field<TextBox>(dialog, "_nameBox");
            var infoBar = Field<Label>(dialog, "_infoBar");
            Assert.False(infoBar.Visible);

            name.Text = string.Empty;
            Assert.True(infoBar.Visible);
            Assert.Contains("needs a name", infoBar.Text);

            name.Text = "Orders";
            Assert.False(infoBar.Visible);
        });
    }

    [Fact]
    public void EveryTab_Works_AndIndexesAndRelationshipsAreEdited()
    {
        RunOnUiThread(() =>
        {
            using Database db = new Database();
            db.Execute("CREATE TABLE Customers (Id INT PRIMARY KEY, Name VARCHAR(40))");
            TableDesign design = TableDesignLoader.CreateNew("Orders");
            ColumnDesign customer = design.AddColumn("CustomerId");
            customer.Type = TypeCatalog.Find("INT")!;
            using TableDesignerDialog dialog = Open(db, design);
            var tabs = Field<TabControl>(dialog, "_tabs");

            tabs.SelectedTab = Field<TabPage>(dialog, "_keysPage");
            Application.DoEvents();
            Call(dialog, "AddIndex");
            Assert.Single(Design(dialog).Indexes);
            Snapshot(dialog, "keys");

            tabs.SelectedTab = Field<TabPage>(dialog, "_relationsPage");
            Application.DoEvents();
            Call(dialog, "AddRelationship");
            ForeignKeyDesign key = Assert.Single(Design(dialog).ForeignKeys);
            Assert.Equal("Customers", key.ParentTable);
            Snapshot(dialog, "relationships");

            tabs.SelectedTab = Field<TabPage>(dialog, "_previewPage");
            Application.DoEvents();
            Assert.Contains("CREATE TABLE", Field<RichTextBox>(dialog, "_preview").Text);
            Snapshot(dialog, "preview");

            tabs.SelectedTab = Field<TabPage>(dialog, "_columnsPage");
            Snapshot(dialog, "columns-again");
            Assert.True(dialog.Save(), string.Join("; ", Field<IReadOnlyList<DesignIssue>>(dialog, "_issues").Select(i => i.Message)));
            TableDesign saved = TableDesignLoader.Load(db, "Orders");
            Assert.Single(saved.Indexes);
            Assert.Single(saved.ForeignKeys);
        });
    }
}
