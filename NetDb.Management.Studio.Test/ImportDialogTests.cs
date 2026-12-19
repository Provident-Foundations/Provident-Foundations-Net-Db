using System.Diagnostics;
using System.Reflection;
using System.Runtime.ExceptionServices;
using NetDb.Management.Studio.MainUI;
using Provident.Foundations.NetDb;

namespace NetDb.Management.Studio.Test;

public sealed class ImportDialogTests
{
    [Fact]
    public void WizardImportsDelimitedFileIntoNewTable()
    {
        string path = Path.Combine(Path.GetTempPath(), $"netdb-import-{Guid.NewGuid():N}.csv");
        File.WriteAllText(path, "Name,City\r\nAda,London\r\nGrace,New York\r\n");
        try
        {
            RunOnUiThread(() =>
            {
                using Database database = new Database();
                using ImportDialog dialog = new ImportDialog(database)
                {
                    StartPosition = FormStartPosition.Manual,
                    Location = new Point(-12000, 100),
                    ShowInTaskbar = false
                };
                dialog.Show();
                PumpUntil(() => dialog.Enabled, "The dialog did not finish loading.");
                Field<TextBox>(dialog, "_pathBox").Text = path;
                Field<RadioButton>(dialog, "_csvOption").Checked = true;
                Button next = Field<Button>(dialog, "_nextButton");
                next.PerformClick();
                PumpUntil(() => Field<Panel>(dialog, "_mappingPage").Visible, "The mapping page did not open.");
                File.WriteAllText(path, "Name,City\r\nChanged,Elsewhere\r\n");
                Field<TextBox>(dialog, "_tableName").Text = "ImportedPeople";
                next.PerformClick();
                PumpUntil(() => Field<Panel>(dialog, "_optionsPage").Visible, "The options page did not open.");
                next.PerformClick();
                PumpUntil(() => Field<Panel>(dialog, "_reviewPage").Visible, "The review page did not open.");
                next.PerformClick();
                PumpUntil(() => dialog.DialogResult == DialogResult.OK, "The import did not complete.");
                using var result = database.GetTableSnapshot("ImportedPeople");
                Assert.Equal(2, result.Rows.Count);
                Assert.Equal("Ada", result.Rows[0]["Name"]);
                Assert.Equal("New York", result.Rows[1]["City"]);
            });
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void WizardReloadsOptionsAndAppendsMappedValues()
    {
        string path = Path.Combine(Path.GetTempPath(), $"netdb-import-{Guid.NewGuid():N}.txt");
        File.WriteAllText(path, "Name;Age\nAda;36\n");
        try
        {
            RunOnUiThread(() =>
            {
                using Database database = new Database();
                database.Execute("CREATE TABLE People (Name VARCHAR(40) NOT NULL, Age INT NOT NULL)");
                using ImportDialog dialog = new ImportDialog(database) { StartPosition = FormStartPosition.Manual, Location = new Point(-12000, 100), ShowInTaskbar = false };
                dialog.Show();
                Field<TextBox>(dialog, "_pathBox").Text = path;
                Button next = Field<Button>(dialog, "_nextButton");
                next.PerformClick();
                PumpUntil(() => Field<Panel>(dialog, "_mappingPage").Visible, "The mapping page did not open.");
                Field<ComboBox>(dialog, "_destinationMode").SelectedIndex = 1;
                next.PerformClick();
                PumpUntil(() => Field<Panel>(dialog, "_optionsPage").Visible, "The options page did not open.");
                Field<ComboBox>(dialog, "_delimiterBox").SelectedIndex = 3;
                next.PerformClick();
                PumpUntil(() => Field<Panel>(dialog, "_mappingPage").Visible, "Changed options did not return to mapping.");
                next.PerformClick();
                next.PerformClick();
                PumpUntil(() => Field<Panel>(dialog, "_reviewPage").Visible, "The review page did not open.");
                next.PerformClick();
                PumpUntil(() => dialog.DialogResult == DialogResult.OK, "The import did not complete.");
                Assert.Equal("Ada", database.Scalar("SELECT Name FROM People WHERE Age = 36"));
            });
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void CancelWhileWaitingForWriteKeepsDialogOpenAndDoesNotCreateTable()
    {
        string path = Path.Combine(Path.GetTempPath(), $"netdb-import-{Guid.NewGuid():N}.csv");
        File.WriteAllText(path, "Name\nAda\n");
        try
        {
            RunOnUiThread(() =>
            {
                using Database database = new Database();
                using ImportDialog dialog = new ImportDialog(database) { StartPosition = FormStartPosition.Manual, Location = new Point(-12000, 100), ShowInTaskbar = false };
                dialog.Show();
                Field<TextBox>(dialog, "_pathBox").Text = path;
                Button next = Field<Button>(dialog, "_nextButton");
                next.PerformClick();
                PumpUntil(() => Field<Panel>(dialog, "_mappingPage").Visible, "The mapping page did not open.");
                Field<TextBox>(dialog, "_tableName").Text = "CancelledImport";
                next.PerformClick();
                next.PerformClick();
                using ManualResetEventSlim acquired = new ManualResetEventSlim();
                using ManualResetEventSlim release = new ManualResetEventSlim();
                Task blocker = Task.Run(() => database.Write(() => { acquired.Set(); release.Wait(); }));
                try
                {
                    Assert.True(acquired.Wait(TimeSpan.FromSeconds(5)), "Could not acquire the database write lock.");
                    next.PerformClick();
                    Assert.False(next.Enabled);
                    Field<Button>(dialog, "_cancelButton").PerformClick();
                    Label error = Field<Label>(dialog, "_reviewError");
                    PumpUntil(() => error.Text.Contains("cancelled", StringComparison.OrdinalIgnoreCase), "Cancellation was not reported.");
                    Assert.False(dialog.IsDisposed);
                    Assert.NotEqual(DialogResult.OK, dialog.DialogResult);
                }
                finally
                {
                    release.Set();
                    blocker.GetAwaiter().GetResult();
                }
                Assert.DoesNotContain("CancelledImport", database.TableNames);
            });
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void WizardCanConfigureHeaderlessFileAfterDefaultParsingFails()
    {
        string path = Path.Combine(Path.GetTempPath(), $"netdb-import-{Guid.NewGuid():N}.csv");
        File.WriteAllText(path, "same,same\na,b\n");
        try
        {
            RunOnUiThread(() =>
            {
                using Database database = new Database();
                using ImportDialog dialog = new ImportDialog(database) { StartPosition = FormStartPosition.Manual, Location = new Point(-12000, 100), ShowInTaskbar = false };
                dialog.Show();
                Field<TextBox>(dialog, "_pathBox").Text = path;
                Button next = Field<Button>(dialog, "_nextButton");
                next.PerformClick();
                PumpUntil(() => !string.IsNullOrEmpty(Field<Label>(dialog, "_sourceError").Text), "Expected a header error.");
                Field<Button>(dialog, "_sourceOptionsButton").PerformClick();
                Field<CheckBox>(dialog, "_headerCheck").Checked = false;
                next.PerformClick();
                PumpUntil(() => Field<Panel>(dialog, "_mappingPage").Visible, "The mapping page did not open.");
                Assert.Equal("Column1", Field<DataGridView>(dialog, "_mappingGrid").Rows[0].Cells[0].Value);
                Field<TextBox>(dialog, "_tableName").Text = "Headerless";
                next.PerformClick();
                next.PerformClick();
                next.PerformClick();
                Label importError = Field<Label>(dialog, "_reviewError");
                PumpUntil(() => dialog.DialogResult == DialogResult.OK || !string.IsNullOrEmpty(importError.Text), "The import did not complete.");
                Assert.True(dialog.DialogResult == DialogResult.OK, importError.Text);
                Assert.Equal(2L, Convert.ToInt64(database.Scalar("SELECT COUNT(*) FROM Headerless")));
            });
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void ModalWizardImportsHeaderlessFileAfterValidationError()
    {
        string path = Path.Combine(Path.GetTempPath(), $"netdb-import-{Guid.NewGuid():N}.csv");
        File.WriteAllText(path, "same,same\na,b\n");
        try
        {
            RunOnUiThread(() =>
            {
                using Database database = new Database();
                using ImportDialog dialog = new ImportDialog(database) { StartPosition = FormStartPosition.Manual, Location = new Point(-12000, 100), ShowInTaskbar = false };
                using System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer { Interval = 20 };
                Stopwatch elapsed = Stopwatch.StartNew();
                Exception? failure = null;
                int step = 0;
                timer.Tick += (_, _) =>
                {
                    try
                    {
                        if (elapsed.Elapsed > TimeSpan.FromSeconds(10))
                        {
                            throw new TimeoutException($"Modal import stalled at step {step}.");
                        }

                        Button next = Field<Button>(dialog, "_nextButton");
                        if (step == 0)
                        {
                            Field<TextBox>(dialog, "_pathBox").Text = path;
                            step = 1;
                            next.PerformClick();
                        }
                        else if (step == 1 && !string.IsNullOrEmpty(Field<Label>(dialog, "_sourceError").Text))
                        {
                            Field<Button>(dialog, "_sourceOptionsButton").PerformClick();
                            Field<CheckBox>(dialog, "_headerCheck").Checked = false;
                            step = 2;
                            next.PerformClick();
                        }
                        else if (step == 2 && Field<Panel>(dialog, "_mappingPage").Visible)
                        {
                            Field<TextBox>(dialog, "_tableName").Text = "ModalImport";
                            step = 3;
                            next.PerformClick();
                        }
                        else if (step == 3 && Field<Panel>(dialog, "_optionsPage").Visible)
                        {
                            step = 4;
                            next.PerformClick();
                        }
                        else if (step == 4 && Field<Panel>(dialog, "_reviewPage").Visible)
                        {
                            step = 5;
                            next.PerformClick();
                        }
                        else if (step == 5 && !string.IsNullOrEmpty(Field<Label>(dialog, "_reviewError").Text))
                        {
                            throw new InvalidOperationException(Field<Label>(dialog, "_reviewError").Text);
                        }
                    }
                    catch (Exception ex)
                    {
                        failure = ex;
                        timer.Stop();
                        dialog.Close();
                    }
                };
                Application.DoEvents();
                timer.Start();
                DialogResult result = dialog.ShowDialog();
                timer.Stop();
                if (failure is not null)
                {
                    ExceptionDispatchInfo.Capture(failure).Throw();
                }

                Assert.Equal(DialogResult.OK, result);
                Assert.Equal(2L, Convert.ToInt64(database.Scalar("SELECT COUNT(*) FROM ModalImport")));
            });
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void WizardPreviewsAndImportsWorkbook()
    {
        using XlsxImportReaderTests.WorkbookFile file = new XlsxImportReaderTests.WorkbookFile(sheet: "<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\"><sheetData><row r=\"1\"><c r=\"A1\" t=\"inlineStr\"><is><t>Name</t></is></c></row><row r=\"2\"><c r=\"A2\" t=\"inlineStr\"><is><t>Ada</t></is></c></row></sheetData></worksheet>");
        RunOnUiThread(() =>
        {
            using Database database = new Database();
            using ImportDialog dialog = new ImportDialog(database) { StartPosition = FormStartPosition.Manual, Location = new Point(-12000, 100), ShowInTaskbar = false };
            dialog.Show();
            Field<TextBox>(dialog, "_pathBox").Text = file.Path;
            Field<Button>(dialog, "_previewButton").PerformClick();
            PumpUntil(() => Field<DataGridView>(dialog, "_previewGrid").Rows.Count == 1, "The workbook preview did not load.");
            Assert.Equal(2, Field<ComboBox>(dialog, "_sheetBox").Items.Count);
            Button next = Field<Button>(dialog, "_nextButton");
            next.PerformClick();
            Field<TextBox>(dialog, "_tableName").Text = "WorkbookData";
            next.PerformClick();
            next.PerformClick();
            next.PerformClick();
            PumpUntil(() => dialog.DialogResult == DialogResult.OK, "The workbook import did not complete.");
            Assert.Equal("Ada", database.Scalar("SELECT Name FROM WorkbookData"));
        });
    }

    [Fact]
    public void WizardRejectsSourcesBeyondFieldLimit()
    {
        string path = Path.Combine(Path.GetTempPath(), $"netdb-import-{Guid.NewGuid():N}.csv");
        File.WriteAllText(path, string.Join(",", Enumerable.Range(1, 1025).Select(i => "Field" + i)));
        try
        {
            RunOnUiThread(() =>
            {
                using Database database = new Database();
                using ImportDialog dialog = new ImportDialog(database) { StartPosition = FormStartPosition.Manual, Location = new Point(-12000, 100), ShowInTaskbar = false };
                dialog.Show();
                Field<TextBox>(dialog, "_pathBox").Text = path;
                Field<Button>(dialog, "_nextButton").PerformClick();
                Label error = Field<Label>(dialog, "_sourceError");
                PumpUntil(() => !string.IsNullOrEmpty(error.Text), "Expected a source size error.");
                Assert.Contains("1,024 fields", error.Text);
                Assert.Empty(database.TableNames);
            });
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void WizardReportsUnsupportedAccessSource()
    {
        RunOnUiThread(() =>
        {
            using Database database = new Database();
            using ImportDialog dialog = new ImportDialog(database) { StartPosition = FormStartPosition.Manual, Location = new Point(-12000, 100), ShowInTaskbar = false };
            dialog.Show();
            Field<RadioButton>(dialog, "_accessOption").Checked = true;
            Field<TextBox>(dialog, "_pathBox").Text = "example.accdb";
            Field<Button>(dialog, "_nextButton").PerformClick();
            Assert.Contains("not supported", Field<Label>(dialog, "_sourceError").Text);
            Assert.True(Field<Panel>(dialog, "_sourcePage").Visible);
            Assert.Empty(database.TableNames);
        });
    }

    [Fact]
    public void WizardDoesNotAdvanceWhenFileIsMissing()
    {
        RunOnUiThread(() =>
        {
            using Database database = new Database();
            using ImportDialog dialog = new ImportDialog(database)
            {
                StartPosition = FormStartPosition.Manual,
                Location = new Point(-12000, 100),
                ShowInTaskbar = false
            };
            dialog.Show();
            PumpUntil(() => dialog.Enabled, "The dialog did not finish loading.");
            Field<Button>(dialog, "_nextButton").PerformClick();
            PumpUntil(() => !string.IsNullOrWhiteSpace(Field<Label>(dialog, "_sourceError").Text), "Expected a validation message.");
            Assert.True(Field<Panel>(dialog, "_sourcePage").Visible);
            Assert.Empty(database.TableNames);
        });
    }

    private static T Field<T>(object instance, string name) where T : class =>
        (T)(instance.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(instance)
            ?? throw new MissingFieldException(instance.GetType().FullName, name));

    private static void PumpUntil(Func<bool> condition, string message)
    {
        SynchronizationContext? context = SynchronizationContext.Current;
        Stopwatch timer = Stopwatch.StartNew();
        while (!condition() && timer.Elapsed < TimeSpan.FromSeconds(10))
        {
            Application.DoEvents();
            // DoEvents can restore the base context when its nested pump returns.
            SynchronizationContext.SetSynchronizationContext(context);
            Thread.Sleep(10);
        }
        Assert.True(condition(), message);
    }

    private static void RunOnUiThread(Action action)
    {
        Exception? error = null;
        Thread thread = new Thread(() =>
        {
            using WindowsFormsSynchronizationContext context = new WindowsFormsSynchronizationContext();
            SynchronizationContext.SetSynchronizationContext(context);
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
        Assert.True(thread.Join(TimeSpan.FromSeconds(40)), "The STA test thread did not complete.");
        if (error is not null)
        {
            ExceptionDispatchInfo.Capture(error).Throw();
        }
    }
}
