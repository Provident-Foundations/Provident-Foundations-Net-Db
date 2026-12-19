using System.Reflection;
using System.Runtime.ExceptionServices;
using NetDb.Management.Studio.TableData;
using Provident.Foundations.NetDb;

namespace NetDb.Management.Studio.Test;

/// <summary>
/// Drives the table data window itself, on a UI thread, through the same members its controls use.
/// </summary>
public sealed class TableDataDialogTests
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

    private static Database Sample()
    {
        Database db = new Database();
        db.Execute("CREATE TABLE People (Id INT IDENTITY(1,1) PRIMARY KEY, Name VARCHAR(10) NOT NULL, Age INT NULL, Country VARCHAR(20) NOT NULL DEFAULT 'Canada', Active BIT NOT NULL DEFAULT 1)");
        db.Execute("INSERT INTO People (Name, Age) VALUES ('Ada', 36), ('Grace', NULL), ('Linus', 54)");
        return db;
    }

    private static TableDataDialog Open(Database db, bool editing, int limit = 1000)
    {
        TableDataDialog dialog = new TableDataDialog(db, "People", editing, limit)
        {
            StartPosition = FormStartPosition.Manual,
            Location = new Point(-12000, 100),
            ShowInTaskbar = false,
        };
        dialog.Show();
        Application.DoEvents();
        return dialog;
    }

    private static void Snapshot(TableDataDialog dialog, string name)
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

    private static long Count(Database db) => Convert.ToInt64(db.Scalar("SELECT COUNT(*) FROM People"));

    [Fact]
    public void ReadOnly_ShowsTheRows_AndCannotBeTypedInto()
    {
        RunOnUiThread(() =>
        {
            using Database db = Sample();
            using TableDataDialog dialog = Open(db, false);
            var grid = Field<DataGridView>(dialog, "_grid");

            Assert.False(dialog.IsEditing);
            Assert.Equal(3, dialog.RowsShown);
            Assert.Equal(3, grid.RowCount);
            Assert.Equal(5, grid.ColumnCount);
            Assert.Equal("Ada", grid[1, 0].Value);
            Assert.True(grid.Columns.Cast<DataGridViewColumn>().All(c => c.ReadOnly));
            Assert.Equal("Rows: People", dialog.Text);
        });
    }

    [Fact]
    public void Editing_AddsAPlaceholderRow_AndMakesTheKeyReadOnly()
    {
        RunOnUiThread(() =>
        {
            using Database db = Sample();
            using TableDataDialog dialog = Open(db, true);
            var grid = Field<DataGridView>(dialog, "_grid");

            Assert.Equal(4, grid.RowCount);
            Assert.True(grid.Columns[0].ReadOnly);
            Assert.False(grid.Columns[1].ReadOnly);
            Assert.Equal("Edit rows: People", dialog.Text);

            Assert.True(dialog.SetEditing(false));
            Assert.Equal(3, grid.RowCount);
        });
    }

    [Fact]
    public void ANewRow_TypedInTheLastRow_IsSavedWithItsDefaults()
    {
        RunOnUiThread(() =>
        {
            using Database db = Sample();
            using TableDataDialog dialog = Open(db, true);
            var grid = Field<DataGridView>(dialog, "_grid");

            grid[1, 3].Value = "Alan";
            Application.DoEvents();
            grid[1, 1].Value = "Grace H.";
            Snapshot(dialog, "data-pending");

            Assert.Equal(2, dialog.PendingCount);
            Assert.Equal(5, grid.RowCount);
            Assert.True(dialog.SaveRows());

            Assert.Equal(0, dialog.PendingCount);
            Assert.Equal(4, Count(db));
            Assert.Equal(4, dialog.RowsShown);
            Assert.Equal(4, grid[0, 3].Value);
            Assert.Equal("Canada", grid[3, 3].Value);
            Assert.Equal(true, grid[4, 3].Value);
        });
    }

    [Fact]
    public void ARowThatBreaksARule_StaysPendingWithItsError_AndCanBeReverted()
    {
        RunOnUiThread(() =>
        {
            using Database db = Sample();
            using TableDataDialog dialog = Open(db, true);
            var grid = Field<DataGridView>(dialog, "_grid");

            grid[2, 3].Value = 12;
            Application.DoEvents();

            Assert.False(dialog.SaveRows());
            Assert.Equal(1, dialog.PendingCount);
            Assert.Equal(3, Count(db));
            Assert.True(Field<Label>(dialog, "_infoBar").Visible);
            Assert.False(string.IsNullOrEmpty(grid.Rows[3].ErrorText));

            grid.CurrentCell = grid[2, 3];
            dialog.RevertCurrentRow();

            Assert.Equal(0, dialog.PendingCount);
            Assert.Equal(3, dialog.RowsShown);
            Assert.False(Field<Label>(dialog, "_infoBar").Visible);
        });
    }

    [Fact]
    public void ChangingACell_UpdatesOnlyThatRow()
    {
        RunOnUiThread(() =>
        {
            using Database db = Sample();
            using TableDataDialog dialog = Open(db, true);
            var grid = Field<DataGridView>(dialog, "_grid");

            grid[1, 0].Value = "Augusta";
            Assert.Equal(1, dialog.PendingCount);
            Assert.True(dialog.SaveRows());

            Assert.Equal("Augusta", db.Scalar("SELECT Name FROM People WHERE Id = 1"));
            Assert.Equal("Grace", db.Scalar("SELECT Name FROM People WHERE Id = 2"));
        });
    }

    [Fact]
    public void ARowSomeoneElseDeleted_IsReportedOnSave()
    {
        RunOnUiThread(() =>
        {
            using Database db = Sample();
            using TableDataDialog dialog = Open(db, true);
            var grid = Field<DataGridView>(dialog, "_grid");
            db.Execute("DELETE FROM People WHERE Id = 1");

            grid[1, 0].Value = "Augusta";

            Assert.False(dialog.SaveRows());
            Assert.Contains("no longer exists", grid.Rows[0].ErrorText);
        });
    }

    [Fact]
    public void SetNull_SavesTheRow_AndSkipsColumnsThatCannotBeNull()
    {
        RunOnUiThread(() =>
        {
            using Database db = Sample();
            using TableDataDialog dialog = Open(db, true);
            var grid = Field<DataGridView>(dialog, "_grid");

            grid.ClearSelection();
            grid[2, 0].Selected = true;
            grid[1, 0].Selected = true;
            dialog.SetSelectionToNull();

            Assert.Equal(0, dialog.PendingCount);
            Assert.True(db.Scalar("SELECT Age FROM People WHERE Id = 1") is null or DBNull);
            Assert.Equal("Ada", db.Scalar("SELECT Name FROM People WHERE Id = 1"));
        });
    }

    [Fact]
    public void Delete_OfARowThatWasNeverSaved_JustDiscardsIt()
    {
        RunOnUiThread(() =>
        {
            using Database db = Sample();
            using TableDataDialog dialog = Open(db, true);
            var grid = Field<DataGridView>(dialog, "_grid");
            grid[1, 3].Value = "Temp";
            Application.DoEvents();
            Assert.Equal(1, dialog.PendingCount);

            grid.ClearSelection();
            grid.Rows[3].Selected = true;
            Assert.True(dialog.DeleteSelection());

            Assert.Equal(0, dialog.PendingCount);
            Assert.Equal(3, dialog.RowsShown);
            Assert.Equal(3, Count(db));
        });
    }

    [Fact]
    public void Reload_WithALimit_ShowsFewerRows_AndReportsTheTotal()
    {
        RunOnUiThread(() =>
        {
            using Database db = Sample();
            using TableDataDialog dialog = Open(db, false);

            Assert.True(dialog.Reload(2));

            Assert.Equal(2, dialog.RowsShown);
            Assert.Contains("2 of 3", Field<ToolStripStatusLabel>(dialog, "_statusSummary").Text);
        });
    }

    [Fact]
    public void ClickingAHeader_SortsTheRows_BothWays()
    {
        RunOnUiThread(() =>
        {
            using Database db = Sample();
            using TableDataDialog dialog = Open(db, false);
            var grid = Field<DataGridView>(dialog, "_grid");
            MethodInfo click = typeof(TableDataDialog).GetMethod("HandleColumnHeaderClick", Private)!;
            DataGridViewCellMouseEventArgs args = new DataGridViewCellMouseEventArgs(1, -1, 0, 0, new MouseEventArgs(MouseButtons.Left, 1, 0, 0, 0));

            click.Invoke(dialog, [grid, args]);
            Assert.Equal("Ada", grid[1, 0].Value);
            click.Invoke(dialog, [grid, args]);
            Assert.Equal("Linus", grid[1, 0].Value);
        });
    }

    [Fact]
    public void ANewRow_LeftBlank_IsDropped()
    {
        RunOnUiThread(() =>
        {
            using Database db = Sample();
            using TableDataDialog dialog = Open(db, true);
            var grid = Field<DataGridView>(dialog, "_grid");

            grid[1, 3].Value = "x";
            grid[1, 3].Value = null;
            Assert.True(dialog.SaveRows());

            Assert.Equal(3, dialog.RowsShown);
            Assert.Equal(3, Count(db));
        });
    }

    [Fact]
    public void TheStateChangedEvent_FiresWhenRowsArePending()
    {
        RunOnUiThread(() =>
        {
            using Database db = Sample();
            using TableDataDialog dialog = Open(db, true);
            var grid = Field<DataGridView>(dialog, "_grid");
            int raised = 0;
            dialog.StateChanged += (_, _) => raised++;

            grid[1, 0].Value = "Augusta";

            Assert.True(raised > 0);
            Assert.EndsWith(" *", dialog.Text);
            dialog.SaveRows();
            Assert.DoesNotContain("*", dialog.Text);
        });
    }
}
