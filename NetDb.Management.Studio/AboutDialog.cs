using Provident.Foundations.Abstractions;
using Provident.Foundations.NetDb;
using Provident.Foundations.WinForm.Dialogs;
using Provident.Foundations.WinForms.Controls;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;

namespace NetDb.Management.Studio;

/// <summary>
/// Provides the About dialog for the application.
/// </summary>
public partial class AboutDialog : ProvidentDialogBase
{

    #region Private Member Declarations

    [DllImport("user32.dll")]
    private static extern bool ReleaseCapture();

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(
        IntPtr hWnd,
        int msg,
        IntPtr wParam,
        IntPtr lParam);

    private const int WM_NCLBUTTONDOWN = 0xA1;
    private const int HTCAPTION = 0x2;

    #endregion

    #region Constructor / Dispose Methods
    /// <summary>
    /// Initializes a new instance of the <see cref="AboutDialog"/> class.
    /// </summary>
    /// <remarks>
    /// This is the default constructor.
    /// </remarks>
    public AboutDialog()
    {
        InitializeComponent();

    }

    /// <summary>
    /// Cleans up any resources being used.
    /// </summary>
    /// <param name="disposing"></param>
    protected override void Dispose(bool disposing)
    {
        if (!IsDisposed && disposing)
        {
            components?.Dispose();
        }

        components = null;
        base.Dispose(disposing);
    }
    #endregion

    #region Protected Method Overrides
    protected override void InitializeDataContent()
    {
        var about = new AboutInfo
        {
            ApplicationName = "NetDB Management Studio",
            Publisher = "Provident Foundations",
            Version = "11.98.1.0",
            Edition = "Professional",
            Release = "Alpha",
            Copyright = "Copyright © 2026 by Provident Foundations.  All rights reserved."
        };

        var current = Assembly.GetExecutingAssembly();
        var pfFramework = Assembly.GetAssembly(typeof(DisposableObjectBase));
        var ctlFramework = Assembly.GetAssembly(typeof(ProvidentControlBase));
        var netDb = Assembly.GetAssembly(typeof(Database));
        var framework = Assembly.GetAssembly(typeof(object));

        var currentAssemblyName = current.GetName();
        var netDbAssemblyName = netDb.GetName();

        if (currentAssemblyName is not null)
        {
            about.Components.Add(new ComponentInfo { Name = currentAssemblyName.Name, Version = currentAssemblyName?.Version?.ToString() });
        }
        if (netDbAssemblyName is not null)
        {
            about.Components.Add(new ComponentInfo { Name = netDbAssemblyName.Name, Version = netDbAssemblyName?.Version?.ToString() });
        }
        about.Components.Add(new ComponentInfo { Name = pfFramework?.GetName().Name, Version = pfFramework?.GetName().Version?.ToString() });
        about.Components.Add(new ComponentInfo { Name = ctlFramework?.GetName().Name, Version = ctlFramework?.GetName().Version?.ToString() });
        about.Components.Add(new ComponentInfo { Name = framework?.GetName().Name, Version = framework?.GetName().Version?.ToString() });
        about.Components.Add(new ComponentInfo { Name = "Windows", Version = System.Environment.OSVersion.ToString() });

        //
        // Color palette
        //
        Color navy = Color.FromArgb(8, 28, 52);
        Color panelBlue = Color.FromArgb(16, 43, 71);
        Color headerBlue = Color.FromArgb(23, 58, 96);
        Color glassBlue = Color.FromArgb(49, 96, 143);
        Color silver = Color.FromArgb(184, 181, 166);
        Color secondaryText = Color.FromArgb(196, 208, 221);
        Color white = Color.White;

        //
        // Application information labels
        //
        ConfigureCaption(ApplicationCaptionLabel, "Application:", secondaryText);
        ConfigureValue(ApplicationValueLabel, about.ApplicationName, white);

        ConfigureCaption(VersionCaptionLabel, "Version:", secondaryText);
        ConfigureValue(VersionValueLabel, about.Version, white);

        ConfigureCaption(EditionCaptionLabel, "Edition:", secondaryText);
        ConfigureValue(EditionValueLabel, about.Edition, white);

        ConfigureCaption(ReleaseCaptionLabel, "Release:", secondaryText);
        ConfigureValue(ReleaseValueLabel, about.Release, white);

        ConfigureCaption(ArchitectureCaptionLabel, "Architecture:", secondaryText);
        ConfigureValue(ArchitectureValueLabel, "x64", white);

        ConfigureCaption(FrameworkCaptionLabel, "Framework:", secondaryText);
        ConfigureValue(FrameworkValueLabel, ".NET 11", white);

        ComponentsGrid.DataSource = about.Components;
    }

    /// <summary>
    /// Creates and assigns event handlers for the dialog's controls.
    /// </summary>
    protected override void AssignEventHandlers()
    {
        CopyInfoButton.Click += HandleCopyInfoClicked;
        CloseButton.Click += HandleCloseClicked;
        OkButton.Click += HandleCloseClicked;

        HeaderPanel.MouseDown += HandleMouseDownOnHeader;
    }

    /// <summary>
    /// Removes the event handlers for the dialog's controls.
    /// </summary>
    protected override void RemoveEventHandlers()
    {
        CopyInfoButton.Click -= HandleCopyInfoClicked;
        CloseButton.Click -= HandleCloseClicked;
        OkButton.Click -= HandleCloseClicked;

        HeaderPanel.MouseDown -= HandleMouseDownOnHeader;

    }

    /// <summary>
    /// Sets the state of the dialog when busy.
    /// </summary>
    protected override void SetPreLoadState()
    {
        Cursor = Cursors.WaitCursor;
        MainLayoutTable.Enabled = false;
        Application.DoEvents();
        SuspendLayout();
    }

    /// <summary>
    /// Sets the state of the dialog when idle.
    /// </summary>
    protected override void SetPostLoadState()
    {
        Cursor = Cursors.Default;
        MainLayoutTable.Enabled = true;
        ResumeLayout();
    }
    #endregion

    #region Private Event Handlers
    private void HandleMouseDownOnHeader(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        ReleaseCapture();

        SendMessage(
            Handle,
            WM_NCLBUTTONDOWN,
            (IntPtr)HTCAPTION,
            IntPtr.Zero);
    }

    /// <summary>
    /// Handles the event when the Copy Info button is clicked.
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private void HandleCopyInfoClicked(object? sender, EventArgs e)
    {
        SetPreLoadState();

        StringBuilder builder = new StringBuilder();

        builder.AppendLine("Application Information");
        builder.AppendLine();

        builder.AppendLine($"Application: {Application.ProductName}");
        builder.AppendLine($"Version: {Application.ProductVersion}");
        builder.AppendLine();

        builder.AppendLine("Components:");

        foreach (DataGridViewRow row in ComponentsGrid.Rows)
        {
            if (row.IsNewRow)
            {
                continue;
            }

            var name = row.Cells[0].Value?.ToString();
            var version = row.Cells[1].Value?.ToString();

            builder.AppendLine($"{name}: {version}");
        }

        Clipboard.SetText(builder.ToString());
        SetPostLoadState();
    }

    /// <summary>
    /// Handles the event when the Close button is clicked.
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private void HandleCloseClicked(object? sender, EventArgs e)
    {
        SetPreLoadState();
        Close();
    }
    #endregion

    #region Private Methods / Functions

    private static void ConfigureCaption(Label label, string text, Color foreground)
    {
        label.AutoSize = false;
        label.Dock = DockStyle.Fill;
        label.Margin = Padding.Empty;
        label.Padding = new Padding(0, 0, 5, 0);

        label.Text = text;
        label.ForeColor = foreground;
        label.BackColor = Color.Transparent;
        label.TextAlign = ContentAlignment.MiddleLeft;
    }

    private static void ConfigureValue(Label label, string text, Color foreground)
    {
        label.AutoSize = false;
        label.Dock = DockStyle.Fill;
        label.Margin = Padding.Empty;
        label.Padding = Padding.Empty;

        label.Text = text;
        label.ForeColor = foreground;
        label.BackColor = Color.Transparent;
        label.TextAlign = ContentAlignment.MiddleLeft;
        label.AutoEllipsis = true;
    }
    #endregion
}
