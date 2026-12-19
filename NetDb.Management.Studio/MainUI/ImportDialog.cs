using System.Data;
using NetDb.Management.Studio.Importing;
using Provident.Foundations.NetDb;
using Provident.Foundations.WinForm.Dialogs;

namespace NetDb.Management.Studio.MainUI;

/// <summary>Guides the user through importing a file into an open database.</summary>
public partial class ImportDialog : ProvidentDialogBase
{
    private readonly Database? _database;
    private CancellationTokenSource? _operation;
    private ImportData? _data;
    private int _step;
    private bool _busy;
    private bool _updating;
    private bool _optionsChanged;
    private bool _earlyOptions;
    private bool _cannotRetry;

    private sealed record ImportData(string[] Headers, string[][] Rows);

    /// <summary>Initializes a dialog for the Windows Forms designer.</summary>
    public ImportDialog() => InitializeComponent();

    /// <summary>Initializes a dialog for an open database.</summary>
    /// <param name="database">The destination database.</param>
    public ImportDialog(Database database) : this() => _database = database ?? throw new ArgumentNullException(nameof(database));

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _operation?.Cancel();
            components?.Dispose();
        }
        components = null;
        base.Dispose(disposing);
    }

    /// <inheritdoc />
    protected override void AssignEventHandlers()
    {
        _cancelButton.Click += CancelClicked;
        _backButton.Click += BackClicked;
        _nextButton.Click += NextClicked;
        _browseButton.Click += BrowseClicked;
        _sourceOptionsButton.Click += SourceOptionsClicked;
        _previewButton.Click += PreviewClicked;
        _destinationMode.SelectedIndexChanged += DestinationChanged;
        _tableList.SelectedIndexChanged += DestinationChanged;
        _headerCheck.CheckedChanged += OptionsChanged;
        _delimiterBox.SelectedIndexChanged += OptionsChanged;
        _pathBox.TextChanged += SourceChanged;
        _fileOption.CheckedChanged += SourceChanged;
        _csvOption.CheckedChanged += SourceChanged;
        _excelOption.CheckedChanged += SourceChanged;
        _accessOption.CheckedChanged += SourceChanged;
        _sheetBox.SelectedIndexChanged += SheetChanged;
        if (_database is not null)
        {
            _tableList.Items.AddRange(_database.TableNames.Cast<object>().ToArray());
        }

        if (_tableList.Items.Count > 0)
        {
            _tableList.SelectedIndex = 0;
        }

        UpdateDestination();
        ShowStep(0);
    }

    /// <inheritdoc />
    protected override void RemoveEventHandlers()
    {
        _cancelButton.Click -= CancelClicked;
        _backButton.Click -= BackClicked;
        _nextButton.Click -= NextClicked;
        _browseButton.Click -= BrowseClicked;
        _sourceOptionsButton.Click -= SourceOptionsClicked;
        _previewButton.Click -= PreviewClicked;
        _destinationMode.SelectedIndexChanged -= DestinationChanged;
        _tableList.SelectedIndexChanged -= DestinationChanged;
        _headerCheck.CheckedChanged -= OptionsChanged;
        _delimiterBox.SelectedIndexChanged -= OptionsChanged;
        _pathBox.TextChanged -= SourceChanged;
        _fileOption.CheckedChanged -= SourceChanged;
        _csvOption.CheckedChanged -= SourceChanged;
        _excelOption.CheckedChanged -= SourceChanged;
        _accessOption.CheckedChanged -= SourceChanged;
        _sheetBox.SelectedIndexChanged -= SheetChanged;
    }

    /// <inheritdoc />
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (_busy)
        {
            _operation?.Cancel();
            _statusLabel.Text = "Cancelling; waiting for the current operation to finish...";
            e.Cancel = true;
        }
        base.OnFormClosing(e);
    }

    private void CancelClicked(object? sender, EventArgs e)
    {
        if (_busy)
        {
            _operation?.Cancel();
            _statusLabel.Text = "Cancelling; waiting for the current operation to finish...";
            return;
        }
        DialogResult = DialogResult.Cancel;
        Close();
    }

    private void BackClicked(object? sender, EventArgs e)
    {
        if (_step == 2 && _earlyOptions)
        {
            _earlyOptions = false;
            ShowStep(0);
        }
        else
        {
            ShowStep(Math.Max(0, _step - 1));
        }
    }

    private void SourceOptionsClicked(object? sender, EventArgs e)
    {
        _earlyOptions = true;
        ShowStep(2);
    }

    private async void PreviewClicked(object? sender, EventArgs e) => await LoadSourceAsync();

    private async void NextClicked(object? sender, EventArgs e)
    {
        if (_busy || _cannotRetry)
        {
            return;
        }

        if (_step == 0)
        {
            if ((_data is not null && !_optionsChanged) || await LoadSourceAsync())
            {
                BuildMappings();
                ShowStep(1);
            }
        }
        else if (_step == 1)
        {
            if (TryGetMappings(out _, out _, allowEmpty: true))
            {
                ShowStep(2);
            }
        }
        else if (_step == 2)
        {
            if (_earlyOptions || _optionsChanged)
            {
                if (await LoadSourceAsync())
                {
                    _earlyOptions = false;
                    BuildMappings();
                    _mappingError.Text = "Review the field mappings for these import options.";
                    ShowStep(1);
                }
                return;
            }
            if (!TryGetMappings(out string table, out List<ImportMapping>? mappings))
            {
                ShowStep(1);
                return;
            }
            _reviewText.Text = $"Source: {_pathBox.Text}\n" +
                (_sheetBox.SelectedItem is XlsxSheet ? $"Worksheet: {_sheetBox.Text}\n" : string.Empty) +
                $"Destination: {table}\nMode: {_destinationMode.Text}\nRows: {_data!.Rows.Length:N0}\n" +
                $"First row contains headers: {(_headerCheck.Checked ? "Yes" : "No")}\n\n" +
                string.Join("\n", mappings.Select(m => $"{_data.Headers[m.SourceIndex]}  →  {m.DestinationColumn}"));
            ShowStep(3);
        }
        else
        {
            await ImportAsync();
        }
    }

    private void BrowseClicked(object? sender, EventArgs e)
    {
        using var picker = new OpenFileDialog
        {
            Title = "Select a file to import",
            Filter = "Supported files|*.csv;*.tsv;*.txt;*.xlsx|Text files|*.csv;*.tsv;*.txt|Excel workbooks|*.xlsx;*.xls|Access databases|*.accdb;*.mdb|All files|*.*",
            CheckFileExists = true
        };
        if (picker.ShowDialog(this) == DialogResult.OK)
        {
            _pathBox.Text = picker.FileName;
            _ = LoadSourceAsync();
        }
    }

    private void SourceChanged(object? sender, EventArgs e)
    {
        if (_updating)
        {
            return;
        }

        _data = null;
        _previewGrid.Columns.Clear();
        _sourceError.Text = string.Empty;
        _updating = true;
        _sheetBox.Items.Clear();
        _sheetBox.Visible = _sheetLabel.Visible = false;
        _updating = false;
    }

    private async void SheetChanged(object? sender, EventArgs e)
    {
        if (!_updating && !_busy && _step == 0 && _sheetBox.SelectedItem is XlsxSheet)
        {
            await LoadSourceAsync();
        }
    }

    private void OptionsChanged(object? sender, EventArgs e) => _optionsChanged = true;
    private void DestinationChanged(object? sender, EventArgs e)
    {
        UpdateDestination();
        if (_data is not null)
        {
            BuildMappings();
        }
    }

    private void UpdateDestination()
    {
        bool existing = _destinationMode.SelectedIndex == 1;
        _tableList.Enabled = existing;
        _tableName.Enabled = !existing;
    }

    private void ShowStep(int step)
    {
        if (_pageHost.ContainsFocus)
        {
            _nextButton.Focus();
        }

        _step = step;
        _sourcePage.Visible = step == 0;
        _mappingPage.Visible = step == 1;
        _optionsPage.Visible = step == 2;
        _reviewPage.Visible = step == 3;
        _backButton.Enabled = step > 0 && !_busy && !_cannotRetry;
        _nextButton.Enabled = !_busy && !_cannotRetry;
        _nextButton.Text = step == 3 ? "Import" : "Next >";
        Label[] labels = new[] { _stepSource, _stepMapping, _stepOptions, _stepReview };
        for (int i = 0; i < labels.Length; i++)
        {
            labels[i].ForeColor = i == step ? Color.White : Color.LightSteelBlue;
            labels[i].BackColor = i == step ? Color.FromArgb(37, 99, 235) : _sidebar.BackColor;
        }
    }

    private void SetBusy(bool busy)
    {
        _busy = busy;
        if (_step == 0)
        {
            _pathBox.Enabled = _browseButton.Enabled = _previewButton.Enabled = _sourceOptionsButton.Enabled = !busy;
            _fileOption.Enabled = _csvOption.Enabled = _excelOption.Enabled = _accessOption.Enabled = !busy;
            _sheetBox.Enabled = !busy;
        }
        else if (_step == 2)
        {
            _headerCheck.Enabled = _delimiterBox.Enabled = !busy;
        }
        _backButton.Enabled = !busy && _step > 0 && !_cannotRetry;
        _nextButton.Enabled = !busy && !_cannotRetry;
        _cancelButton.Text = busy ? "Cancel operation" : "Cancel";
        Cursor = busy ? Cursors.WaitCursor : Cursors.Default;
    }

    private async Task<bool> LoadSourceAsync()
    {
        if (_busy)
        {
            return false;
        }

        string path = _pathBox.Text.Trim();
        Label error = _step == 2 ? _optionsError : _sourceError;
        if (path.Length == 0)
        {
            error.Text = "Choose a file to import.";
            return false;
        }
        string extension = Path.GetExtension(path).ToLowerInvariant();
        if (_accessOption.Checked || extension is ".mdb" or ".accdb")
        {
            error.Text = "Access import requires a provider and is not supported.";
            return false;
        }
        if (extension == ".xls")
        {
            error.Text = "Legacy .xls files are not supported; save the workbook as .xlsx.";
            return false;
        }
        bool excel = extension == ".xlsx";
        if ((_excelOption.Checked && !excel) || (_csvOption.Checked && excel))
        {
            error.Text = "Choose a file that matches the selected source type.";
            return false;
        }
        if (!excel && extension is not (".csv" or ".tsv" or ".txt"))
        {
            error.Text = "Choose a .csv, .tsv, .txt, or .xlsx file.";
            return false;
        }
        bool headers = _headerCheck.Checked;
        char? delimiter = _delimiterBox.SelectedIndex switch
        {
            1 => ',',
            2 => '\t',
            3 => ';',
            _ => null
        };
        XlsxSheet? selected = _sheetBox.SelectedItem as XlsxSheet;
        _sourceError.Text = string.Empty;
        _optionsError.Text = string.Empty;
        _data = null;
        using var operation = new CancellationTokenSource();
        _operation = operation;
        SetBusy(true);
        try
        {
            if (excel && selected is null)
            {
                IReadOnlyList<XlsxSheet> sheets = await Task.Run(() => XlsxImportReader.GetSheets(path), operation.Token);
                if (sheets.Count == 0)
                {
                    throw new FormatException("The workbook has no worksheets.");
                }

                _updating = true;
                _sheetBox.Items.Clear();
                _sheetBox.DisplayMember = nameof(XlsxSheet.Name);
                _sheetBox.Items.AddRange(sheets.Cast<object>().ToArray());
                _sheetBox.SelectedIndex = 0;
                _sheetBox.Visible = _sheetLabel.Visible = true;
                selected = (XlsxSheet)_sheetBox.SelectedItem!;
                _updating = false;
            }
            ImportData data = await Task.Run(() => ReadData(path, excel, selected, headers, delimiter, operation.Token), operation.Token);
            _data = data;
            _optionsChanged = false;
            _previewGrid.Columns.Clear();
            foreach (string name in data.Headers)
            {
                _previewGrid.Columns.Add(name, name);
            }

            foreach (string[] row in data.Rows.Take(5))
            {
                _previewGrid.Rows.Add(row.Cast<object>().ToArray());
            }

            _statusLabel.Text = $"{data.Rows.Length:N0} rows ready to import.";
            return true;
        }
        catch (OperationCanceledException) { _statusLabel.Text = "Operation cancelled."; return false; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or FormatException or ArgumentException or NotSupportedException or InvalidOperationException)
        {
            error.Text = ex.Message;
            return false;
        }
        finally
        {
            _updating = false;
            _operation = null;
            SetBusy(false);
        }
    }

    private static ImportData ReadData(string path, bool excel, XlsxSheet? sheet, bool headers, char? delimiter, CancellationToken token)
    {
        const int maxColumns = 1024;
        const long maxCells = 2_000_000;
        const long maxCharacters = 32_000_000;
        var rows = new List<string[]>();
        long characters = 0;
        int width = 0;
        void AddRow(string[] row)
        {
            token.ThrowIfCancellationRequested();
            width = Math.Max(width, row.Length);
            foreach (string value in row)
            {
                characters += value.Length;
            }

            if (width > maxColumns || (long)width * (rows.Count + 1) > maxCells || characters > maxCharacters)
            {
                throw new FormatException("The source exceeds the import limit of 1,024 fields, 2,000,000 cells, or 32,000,000 characters.");
            }

            rows.Add(row);
        }

        if (!excel)
        {
            using var source = new DelimitedSource(path, headers, token, delimiter);
            string[] names = source.Headers.ToArray();
            AddRow(names);
            while (source.ReadRow() is { } row)
            {
                AddRow(row);
            }

            return new ImportData(names, rows.Skip(1).ToArray());
        }
        foreach (string[] row in XlsxImportReader.ReadRows(path, sheet!, token))
        {
            AddRow(row);
        }

        if (rows.Count == 0)
        {
            throw new FormatException("The worksheet is empty.");
        }

        if (width == 0)
        {
            throw new FormatException("The worksheet has no fields.");
        }

        string[] namesFromWorkbook = headers ? rows[0].Concat(Enumerable.Repeat(string.Empty, width - rows[0].Length)).ToArray()
            : Enumerable.Range(1, width).Select(i => "Column" + i).ToArray();
        DelimitedSource.ValidateHeaders(namesFromWorkbook);
        string[][] workbookRows = rows.Skip(headers ? 1 : 0)
            .Select(r => r.Concat(Enumerable.Repeat(string.Empty, width - r.Length)).ToArray()).ToArray();
        return new ImportData(namesFromWorkbook, workbookRows);
    }

    private void BuildMappings()
    {
        if (_data is null)
        {
            return;
        }

        _mappingGrid.Rows.Clear();
        HashSet<string>? existing = null;
        if (_destinationMode.SelectedIndex == 1 && _database is not null && _tableList.SelectedItem is string table)
        {
            try
            {
                using DataTable snapshot = _database.GetTableSnapshot(table);
                existing = snapshot.Columns.Cast<DataColumn>().Where(c => !c.AutoIncrement && !c.ReadOnly)
                    .Select(c => c.ColumnName).ToHashSet(StringComparer.OrdinalIgnoreCase);
            }
            catch (Exception ex) when (ex is InvalidOperationException or ArgumentException)
            {
                _mappingError.Text = "Could not read the destination table: " + ex.Message;
                return;
            }
        }
        foreach (string header in _data.Headers)
        {
            _mappingGrid.Rows.Add(header, existing is null || existing.Contains(header) ? header : string.Empty);
        }

        _mappingError.Text = string.Empty;
    }

    private bool TryGetMappings(out string table, out List<ImportMapping> mappings, bool allowEmpty = false)
    {
        table = _destinationMode.SelectedIndex == 1 ? _tableList.SelectedItem as string ?? string.Empty : _tableName.Text.Trim();
        mappings = [];
        _mappingGrid.EndEdit();
        if (string.IsNullOrWhiteSpace(table))
        {
            _mappingError.Text = "Choose or enter a destination table.";
            return false;
        }
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < _mappingGrid.Rows.Count; i++)
        {
            string name = Convert.ToString(_mappingGrid.Rows[i].Cells[1].Value)?.Trim() ?? string.Empty;
            if (name.Length == 0)
            {
                continue;
            }

            if (!names.Add(name))
            {
                _mappingError.Text = "Destination fields must be unique.";
                return false;
            }
            mappings.Add(new ImportMapping(i, name));
        }
        if (mappings.Count == 0 && !allowEmpty)
        {
            _mappingError.Text = "Map at least one field.";
            return false;
        }
        _mappingError.Text = string.Empty;
        return true;
    }

    private async Task ImportAsync()
    {
        if (_database is null || _data is null)
        {
            _reviewError.Text = "An open database and source are required.";
            return;
        }
        if (!TryGetMappings(out string table, out List<ImportMapping>? mappings))
        {
            ShowStep(1);
            return;
        }
        ImportData data = _data;
        using var operation = new CancellationTokenSource();
        _operation = operation;
        _reviewError.Text = string.Empty;
        _statusLabel.Text = "Preparing import...";
        SetBusy(true);
        try
        {
            _statusLabel.Text = "Importing...";
            Func<CancellationToken, IEnumerable<string[]>> rows = _ => data.Rows;
            if (_destinationMode.SelectedIndex == 0)
            {
                ImportColumn[] columns = mappings.Select(m => new ImportColumn(m.DestinationColumn, "VARCHAR")).ToArray();
                await DelimitedImportService.CreateAsync(_database, data.Headers, rows, table, columns, mappings, operation.Token);
            }
            else
            {
                await DelimitedImportService.AppendAsync(_database, data.Headers, rows, table, mappings, operation.Token);
            }

            _operation = null;
            _busy = false;
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (OperationCanceledException) { _reviewError.Text = "Import cancelled before commit; no changes were saved."; }
        catch (DatabaseCommitException ex)
        {
            _cannotRetry = true;
            _reviewError.Text = $"The import {(ex.Outcome == DatabaseCommitOutcome.Committed ? "committed" : "may have committed")}. Close and reopen the database and inspect it before retrying. {ex.Message}";
        }
        catch (AggregateException ex)
        {
            _cannotRetry = true;
            _reviewError.Text = "The import failed and rollback could not be completed. Close and reopen the database before continuing. " + ex.Message;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or FormatException or ArgumentException or InvalidOperationException or DataException or NotSupportedException)
        {
            _reviewError.Text = "Import failed; no changes were saved. " + ex.Message;
        }
        finally
        {
            _operation = null;
            if (!IsDisposed)
            {
                SetBusy(false);
            }
        }
    }
}
