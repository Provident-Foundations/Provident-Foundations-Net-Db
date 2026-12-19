using System.Data;
using System.Reflection;
using System.Runtime.ExceptionServices;
using NetDb.Management.Studio.Controls;
using NetDb.Management.Studio.Events;
using NetDb.Management.Studio.MainUI;
using Provident.Foundations.NetDb;

namespace NetDb.Management.Studio.Test;

public sealed class MenuFunctionalityTests
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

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

    private static T Field<T>(object owner, string name) =>
        (T)(owner.GetType().GetField(name, Private) ?? throw new MissingFieldException(name)).GetValue(owner)!;

    private static object? Call(object owner, string name, params object?[] args) =>
        (owner.GetType().GetMethod(name, Private) ?? throw new MissingMethodException(name)).Invoke(owner, args);

    [Fact]
    public void ReplaceAll_RespectsCaseAndWholeWords_AndDoesNotReprocessReplacement()
    {
        RunOnUiThread(() =>
        {
            using RichTextBox editor = new RichTextBox { Text = "cat Cat cats cat" };
            using TextReplaceDialog dialog = new TextReplaceDialog(editor);
            Field<TextBox>(dialog, "_findText").Text = "cat";
            Field<TextBox>(dialog, "_replaceText").Text = "catcat";
            Field<CheckBox>(dialog, "_matchCase").Checked = true;
            Field<CheckBox>(dialog, "_wholeWord").Checked = true;

            Call(dialog, "ReplaceAll");

            Assert.Equal("catcat Cat cats catcat", editor.Text);
            Assert.Equal("Replaced 2 occurrence(s).", Field<Label>(dialog, "_status").Text);
        });
    }

    [Fact]
    public void ReplaceNext_FindsWrapsAndReplacesSelectedMatch()
    {
        RunOnUiThread(() =>
        {
            using RichTextBox editor = new RichTextBox { Text = "one two ONE" };
            using TextReplaceDialog dialog = new TextReplaceDialog(editor);
            Field<TextBox>(dialog, "_findText").Text = "one";
            Field<TextBox>(dialog, "_replaceText").Text = "x";
            editor.Select(editor.TextLength, 0);

            Assert.True((bool)Call(dialog, "FindNext")!);
            Assert.Equal(0, editor.SelectionStart);
            Call(dialog, "ReplaceNext");
            Assert.Equal("x two ONE", editor.Text);
            Call(dialog, "ReplaceNext");
            Assert.Equal("x two x", editor.Text);
            Call(dialog, "ReplaceNext");
            Assert.Equal("Text not found.", Field<Label>(dialog, "_status").Text);
        });
    }

    [Fact]
    public void ReplaceNext_DoesNotReplacePartOfAWord()
    {
        RunOnUiThread(() =>
        {
            using RichTextBox editor = new RichTextBox { Text = "cats cat" };
            using TextReplaceDialog dialog = new TextReplaceDialog(editor);
            Field<TextBox>(dialog, "_findText").Text = "cat";
            Field<TextBox>(dialog, "_replaceText").Text = "dog";
            Field<CheckBox>(dialog, "_wholeWord").Checked = true;
            editor.Select(0, 3);
            Call(dialog, "ReplaceNext");
            Assert.Equal("cats dog", editor.Text);
        });
    }

    [Fact]
    public void ReplaceAll_CanDeleteMatchesAndReportsNoMatches()
    {
        RunOnUiThread(() =>
        {
            using RichTextBox editor = new RichTextBox { Text = "aaaa" };
            using TextReplaceDialog dialog = new TextReplaceDialog(editor);
            Field<TextBox>(dialog, "_findText").Text = "aa";
            Call(dialog, "ReplaceAll");
            Assert.Empty(editor.Text);
            Assert.Equal("Replaced 2 occurrence(s).", Field<Label>(dialog, "_status").Text);
            Call(dialog, "ReplaceAll");
            Assert.Equal("Replaced 0 occurrence(s).", Field<Label>(dialog, "_status").Text);
        });
    }

    [Fact]
    public void TemplateFile_RoundTripsAndInsertsAtSelection()
    {
        RunOnUiThread(() =>
        {
            string path = Path.Combine(Path.GetTempPath(), $"netdb-template-{Guid.NewGuid():N}.sql");
            try
            {
                QueryDocumentDialog.SaveTemplate(path, "CREATE TABLE [T] ([Id] INT);");
                using QueryDocumentDialog query = new QueryDocumentDialog(1, "before REPLACE after", null);
                query.Show();
                Application.DoEvents();
                SqlSyntaxEditor editor = Field<SqlSyntaxEditor>(query, "QueryEditor");
                editor.Select(7, 7);
                query.InsertTemplate(path);
                Assert.Equal("before CREATE TABLE [T] ([Id] INT); after", editor.Text);
                Assert.True(query.IsDirty);
                editor.Select(7, "CREATE TABLE [T] ([Id] INT);".Length);
                QueryDocumentDialog.SaveTemplate(path, query.SelectedSql);
                Assert.Equal("CREATE TABLE [T] ([Id] INT);", File.ReadAllText(path));
                Assert.Throws<FileNotFoundException>(() => query.InsertTemplate(path + ".missing"));
            }
            finally
            {
                File.Delete(path);
            }
        });
    }

    [Fact]
    public void ViewCommands_ShowMessagesForActiveQuery()
    {
        RunOnUiThread(() =>
        {
            using MainDialog main = new MainDialog { StartPosition = FormStartPosition.Manual, Location = new Point(-12000, 100), ShowInTaskbar = false };
            var manager = Field<DatabaseInstanceManager>(main, "_dbManager");
            typeof(DatabaseInstanceManager).GetField("_database", Private)!.SetValue(manager, new Database());
            main.Show();
            var queries = Field<QueryDialogManager>(main, "_queries");
            queries.NewQuery();
            Application.DoEvents();
            QueryDocumentDialog query = Assert.IsType<QueryDocumentDialog>(queries.ActiveQuery);
            DataTable table = new DataTable();
            table.Columns.Add("Value", typeof(int));
            table.Rows.Add(1);
            query.ShowResult(new QueryResult([table], -1));
            TabControl tabs = Field<TabControl>(query, "OutputTabs");
            Assert.NotEqual("Messages", tabs.SelectedTab!.Text);
            Call(main, "HandleViewMenuOutputClicked", null, EventArgs.Empty);
            Assert.Equal("Messages", tabs.SelectedTab!.Text);
            tabs.SelectedIndex = 0;
            Call(main, "HandleViewMenuErrorListClicked", null, EventArgs.Empty);
            Assert.Equal("Messages", tabs.SelectedTab!.Text);
        });
    }

    [Fact]
    public void ScriptCommands_GenerateSelectedTableIntoQueryAndNewDocument()
    {
        RunOnUiThread(() =>
        {
            using MainDialog main = new MainDialog { StartPosition = FormStartPosition.Manual, Location = new Point(-12000, 100), ShowInTaskbar = false };
            var manager = Field<DatabaseInstanceManager>(main, "_dbManager");
            Database db = new Database();
            db.Execute("CREATE TABLE People (Id INT PRIMARY KEY, Name VARCHAR(40)); CREATE INDEX ix_people_name ON People (Name); COMMENT ON TABLE People IS 'people';");
            typeof(DatabaseInstanceManager).GetField("_database", Private)!.SetValue(manager, db);
            main.Show();
            var explorer = Field<ObjectExplorerControl>(main, "ObjectExplorer");
            explorer.SetDatabase(db);
            TreeNode tableNode = FindTableNode(explorer.DatabaseTree.Nodes, "People")!;
            explorer.DatabaseTree.SelectedNode = tableNode;
            var queries = Field<QueryDialogManager>(main, "_queries");
            queries.NewQuery();
            Application.DoEvents();
            QueryDocumentDialog query = Assert.IsType<QueryDocumentDialog>(queries.ActiveQuery);
            Call(query, "HandleCreateTableScriptClick", null, EventArgs.Empty);
            string inserted = Field<SqlSyntaxEditor>(query, "QueryEditor").Text;
            Assert.Contains("CREATE TABLE [People]", inserted);
            Assert.Contains("CREATE INDEX [ix_people_name]", inserted);
            Assert.Contains("COMMENT ON TABLE", inserted);
            using Database copy = new Database();
            copy.Execute(inserted);
            Assert.Equal("people", copy.GetDescription("People"));

            Call(main, "HandleScriptTableRequested", null, new TableEventArgs((DataTable)tableNode.Tag!));
            QueryDocumentDialog newQuery = Assert.IsType<QueryDocumentDialog>(queries.ActiveQuery);
            Assert.NotSame(query, newQuery);
            Assert.Contains("CREATE TABLE [People]", Field<SqlSyntaxEditor>(newQuery, "QueryEditor").Text);
        });
    }

    private static TreeNode? FindTableNode(TreeNodeCollection nodes, string name)
    {
        foreach (TreeNode node in nodes)
        {
            if (node.Tag is DataTable table && table.TableName == name)
            {
                return node;
            }
            TreeNode? found = FindTableNode(node.Nodes, name);
            if (found is not null)
            {
                return found;
            }
        }
        return null;
    }
}
