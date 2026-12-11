using System.Data;

namespace NetDb.Management.Studio;

/// <summary>Provides a SQL editor and displays its results in an MDI document.</summary>
internal sealed class QueryDocument : Form
{
    private readonly RichTextBox editor = new()
    {
        Dock = DockStyle.Fill,
        Font = new Font("Consolas", 10),
        AcceptsTab = true,
        WordWrap = false,
        DetectUrls = false
    };
    private readonly TabControl output = new() { Dock = DockStyle.Fill };
    private readonly TextBox messages = new()
    {
        Multiline = true,
        ReadOnly = true,
        Dock = DockStyle.Fill,
        ScrollBars = ScrollBars.Both,
        WordWrap = false
    };
    private readonly string untitledName;
    private string? fileName;
    private bool dirty;
    private bool executing;

    public QueryDocument(int number, string? sql, string? fileName)
    {
        untitledName = $"Query {number}";
        this.fileName = fileName;
        Text = DocumentName;
        Width = 850;
        Height = 600;
        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            Size = new Size(800, 550),
            SplitterDistance = 300
        };
        split.Panel1.Controls.Add(editor);
        split.Panel2.Controls.Add(output);
        Controls.Add(split);
        editor.Text = sql ?? "";
        dirty = fileName is null && !string.IsNullOrEmpty(sql);
        UpdateTitle();
        editor.TextChanged += (_, _) => { dirty = true; UpdateTitle(); };
        editor.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.F5)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                ExecuteRequested?.Invoke(this, EventArgs.Empty);
            }
        };
        FormClosing += OnClosing;
        ResetOutput();
    }

    public event EventHandler? ExecuteRequested;
    public event EventHandler? DocumentStateChanged;

    public bool IsDirty => dirty;
    public bool HasError { get; private set; }
    public string SelectedSql => string.IsNullOrWhiteSpace(editor.SelectedText) ? editor.Text : editor.SelectedText;

    public void ShowMessages() => output.SelectedTab = output.TabPages[output.TabPages.Count - 1];

    private string DocumentName => fileName is null ? untitledName : Path.GetFileName(fileName);

    public void SetExecuting(bool value)
    {
        executing = value;
        editor.ReadOnly = value;
    }

    public bool Save(bool saveAs)
    {
        string? path = fileName;
        if (saveAs || path is null)
        {
            using var dialog = new SaveFileDialog
            {
                Filter = "SQL files (*.sql)|*.sql|All files (*.*)|*.*",
                DefaultExt = "sql",
                AddExtension = true,
                FileName = path is null ? "" : Path.GetFileName(path)
            };
            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return false;
            }
            path = dialog.FileName;
        }
        try
        {
            File.WriteAllText(path, editor.Text);
            fileName = path;
            dirty = false;
            UpdateTitle();
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, $"Could not save the SQL file.\n\n{ex.Message}", "Save query",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }
    }

    public void ShowResult(QueryResult result)
    {
        ResetOutput();
        int number = 0;
        foreach (DataTable table in result.Tables)
        {
            var grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells,
                DataSource = table
            };
            grid.DefaultCellStyle.NullValue = "NULL";
            var page = new TabPage($"Result {++number} ({table.Rows.Count} rows)");
            page.Controls.Add(grid);
            output.TabPages.Insert(output.TabPages.Count - 1, page);
        }
        messages.Text = result.RecordsAffected < 0
            ? $"Query completed. {result.Tables.Count} result set(s)."
            : $"Query completed. {result.RecordsAffected} row(s) affected; {result.Tables.Count} result set(s).";
        output.SelectedIndex = 0;
    }

    public void ShowCheckpointWarning(Exception error)
    {
        messages.AppendText(Environment.NewLine + Environment.NewLine +
            "An automatic checkpoint failed. The write may have committed; review the database before continuing." +
            Environment.NewLine + error.Message);
        output.SelectedTab = output.TabPages[output.TabPages.Count - 1];
    }

    public void ShowFailure(Exception error)
    {
        ResetOutput();
        HasError = true;
        messages.Text = "Execution or result loading failed. Changes may have committed; check the database before retrying."
            + Environment.NewLine + Environment.NewLine + error;
        output.SelectedIndex = 0;
    }

    private void ResetOutput()
    {
        HasError = false;
        foreach (TabPage page in output.TabPages.Cast<TabPage>().ToArray())
        {
            page.Controls.Remove(messages);
            output.TabPages.Remove(page);
            page.Dispose();
        }
        var messagePage = new TabPage("Messages");
        messagePage.Controls.Add(messages);
        output.TabPages.Add(messagePage);
        messages.Clear();
    }

    private void OnClosing(object? sender, FormClosingEventArgs e)
    {
        if (executing)
        {
            e.Cancel = true;
            MessageBox.Show(this, "Wait for the query to finish before closing this window.", "Query running",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (!dirty)
        {
            return;
        }
        DialogResult answer = MessageBox.Show(this, $"Save changes to {DocumentName}?", "Save query",
            MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
        if (answer == DialogResult.Cancel || (answer == DialogResult.Yes && !Save(false)))
        {
            e.Cancel = true;
        }
    }

    private void UpdateTitle()
    {
        Text = DocumentName + (dirty ? " *" : "");
        DocumentStateChanged?.Invoke(this, EventArgs.Empty);
    }
}
