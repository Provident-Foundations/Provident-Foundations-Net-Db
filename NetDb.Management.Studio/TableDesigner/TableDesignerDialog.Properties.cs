using System.Runtime.CompilerServices;

namespace NetDb.Management.Studio.TableDesigner;

internal sealed partial class TableDesignerDialog
{
    #region Private Member Declarations
    private Label _propTitle = null!;
    private Label _propHint = null!;
    private NumericUpDown _lengthBox = null!;
    private CheckBox _maxBox = null!;
    private CheckBox _identityBox = null!;
    private NumericUpDown _seedBox = null!;
    private NumericUpDown _stepBox = null!;
    private TextBox _defaultBox = null!;
    private TextBox _notesBox = null!;
    private Label _lengthLabel = null!;
    private Label _seedLabel = null!;
    private Label _stepLabel = null!;
    private Label _defaultLabel = null!;
    private Label _notesLabel = null!;
    #endregion

    #region Private Methods / Functions
    private Panel BuildPropertiesPanel()
    {
        var panel = new Panel { Dock = DockStyle.Right, Width = 310, BackColor = SystemColors.Control };
        var divider = new Panel { Dock = DockStyle.Left, Width = 1, BackColor = SystemColors.ControlDark };
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            Padding = new Padding(14, 12, 14, 12),
            AutoScroll = true,
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

        _propTitle = new Label { Text = "Column properties", Font = DesignerTheme.BoldFont, AutoSize = true, Margin = new Padding(0, 0, 0, 4), Anchor = AnchorStyles.Left };
        _propHint = new Label { AutoSize = true, MaximumSize = new Size(270, 0), ForeColor = SystemColors.GrayText, Margin = new Padding(0, 0, 0, 10) };
        _lengthLabel = SectionLabel("Length");
        _lengthBox = new NumericUpDown { Minimum = 1, Maximum = 1_000_000, Value = ColumnDesign.DefaultLength, Width = 100, AccessibleName = "Length" };
        _maxBox = new CheckBox { Text = "MAX (no limit)", AutoSize = true, Margin = new Padding(12, 4, 0, 0), AccessibleName = "No length limit" };
        _identityBox = new CheckBox { Text = "Identity (numbers itself)", AutoSize = true, Margin = new Padding(0, 12, 0, 2), AccessibleName = "Identity" };
        _seedLabel = new Label { Text = "Seed", AutoSize = true, Anchor = AnchorStyles.Left, ForeColor = SystemColors.GrayText, Margin = new Padding(0, 0, 6, 0) };
        _stepLabel = new Label { Text = "Step", AutoSize = true, Anchor = AnchorStyles.Left, ForeColor = SystemColors.GrayText, Margin = new Padding(8, 0, 6, 0) };
        _seedBox = new NumericUpDown { Minimum = -999_999_999_999M, Maximum = 999_999_999_999M, Value = 1, Dock = DockStyle.Fill, ThousandsSeparator = false, AccessibleName = "Identity seed" };
        _stepBox = new NumericUpDown { Minimum = -999_999_999_999M, Maximum = 999_999_999_999M, Value = 1, Dock = DockStyle.Fill, ThousandsSeparator = false, AccessibleName = "Identity step" };
        _defaultLabel = SectionLabel("Default value");
        _defaultBox = new TextBox { Dock = DockStyle.Fill, AccessibleName = "Default value", PlaceholderText = "None" };
        _notesLabel = SectionLabel("Description");
        _notesBox = new TextBox { Dock = DockStyle.Fill, Multiline = true, Height = 110, AcceptsReturn = true, ScrollBars = ScrollBars.Vertical, AccessibleName = "Column description", PlaceholderText = "What is stored in this column?" };

        foreach (Control control in new Control[] { _lengthBox, _identityBox, _seedBox, _stepBox, _defaultBox, _notesBox, _maxBox })
        {
            DesignerTheme.Style(control);
        }

        int row = 0;
        layout.Controls.Add(_propTitle, 0, row);
        layout.SetColumnSpan(_propTitle, 4);
        row++;
        layout.Controls.Add(_propHint, 0, row);
        layout.SetColumnSpan(_propHint, 4);
        row++;
        layout.Controls.Add(_lengthLabel, 0, row);
        layout.SetColumnSpan(_lengthLabel, 4);
        row++;
        var lengthRow = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0), WrapContents = false };
        lengthRow.Controls.Add(_lengthBox);
        lengthRow.Controls.Add(_maxBox);
        layout.Controls.Add(lengthRow, 0, row);
        layout.SetColumnSpan(lengthRow, 4);
        row++;
        layout.Controls.Add(_identityBox, 0, row);
        layout.SetColumnSpan(_identityBox, 4);
        row++;
        layout.Controls.Add(_seedLabel, 0, row);
        layout.Controls.Add(_seedBox, 1, row);
        layout.Controls.Add(_stepLabel, 2, row);
        layout.Controls.Add(_stepBox, 3, row);
        row++;
        layout.Controls.Add(_defaultLabel, 0, row);
        layout.SetColumnSpan(_defaultLabel, 4);
        row++;
        layout.Controls.Add(_defaultBox, 0, row);
        layout.SetColumnSpan(_defaultBox, 4);
        row++;
        layout.Controls.Add(_notesLabel, 0, row);
        layout.SetColumnSpan(_notesLabel, 4);
        row++;
        layout.Controls.Add(_notesBox, 0, row);
        layout.SetColumnSpan(_notesBox, 4);

        _lengthBox.ValueChanged += (_, _) => EditCurrent("length", c => c.Length = (int)_lengthBox.Value);
        _maxBox.CheckedChanged += (_, _) => EditCurrent(null, c => c.Length = _maxBox.Checked ? -1 : (int)_lengthBox.Value);
        _identityBox.CheckedChanged += (_, _) => EditCurrent(null, c => c.Identity = _identityBox.Checked);
        _seedBox.ValueChanged += (_, _) => EditCurrent("seed", c => c.Seed = (long)_seedBox.Value);
        _stepBox.ValueChanged += (_, _) => EditCurrent("step", c => c.Step = (long)_stepBox.Value);
        _defaultBox.TextChanged += (_, _) => EditCurrent("default", c => c.Default = _defaultBox.Text.Length == 0 ? null : _defaultBox.Text);
        _notesBox.TextChanged += (_, _) => EditCurrent("notes", c => c.Description = _notesBox.Text.Length == 0 ? null : _notesBox.Text);

        panel.Controls.Add(layout);
        panel.Controls.Add(divider);
        return panel;
    }

    private static Label SectionLabel(string text) => new()
    {
        Text = text,
        AutoSize = true,
        ForeColor = SystemColors.GrayText,
        Margin = new Padding(0, 10, 0, 3),
    };

    private void EditCurrent(string? property, Action<ColumnDesign> change)
    {
        if (_loading || CurrentColumn() is not { } column)
        {
            return;
        }

        Edit(() => change(column), property is null ? null : property + ":" + RuntimeHelpers.GetHashCode(column).ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    private void RefreshProperties()
    {
        ColumnDesign? column = CurrentColumn();
        bool has = column is not null;
        _propTitle.Text = has ? $"Column: {(column!.Name.Length == 0 ? "(unnamed)" : column.Name)}" : "Column properties";
        foreach (Control control in new Control[] { _lengthBox, _maxBox, _identityBox, _seedBox, _stepBox, _defaultBox, _notesBox })
        {
            control.Enabled = has;
        }

        if (column is null)
        {
            _propHint.Text = "Select a column to see and change its properties.";
            return;
        }

        bool hasLength = column.Type.HasLength;
        SetNumber(_lengthBox, column.Length < 0 ? ColumnDesign.DefaultLength : Math.Max(1, column.Length));
        _lengthBox.Enabled = hasLength && column.Length >= 0;
        _maxBox.Enabled = hasLength;
        _maxBox.Checked = hasLength && column.Length < 0;
        _lengthLabel.Text = hasLength ? "Length" : "Length (text columns only)";

        bool identityEditable = column.Type.IsInteger && column.IsNew;
        _identityBox.Checked = column.Identity;
        _identityBox.Enabled = identityEditable;
        SetNumber(_seedBox, column.Seed);
        SetNumber(_stepBox, column.Step);
        _seedBox.Enabled = _stepBox.Enabled = identityEditable && column.Identity;

        _defaultBox.Enabled = !column.Identity;
        SetText(_defaultBox, column.Identity ? string.Empty : column.Default ?? string.Empty);
        SetText(_notesBox, column.Description ?? string.Empty);

        _propHint.Text = !column.Type.IsInteger ? "Only whole-number columns can be identities."
            : !column.IsNew ? "Identity cannot be changed on a column that is already saved."
            : column.Identity ? "An identity column numbers its own rows, so it has no default."
            : string.Empty;
        _propHint.Visible = _propHint.Text.Length > 0;
    }

    private static void SetNumber(NumericUpDown box, decimal value)
    {
        decimal clamped = Math.Clamp(value, box.Minimum, box.Maximum);
        if (box.Value != clamped)
        {
            box.Value = clamped;
        }
    }
    #endregion
}
