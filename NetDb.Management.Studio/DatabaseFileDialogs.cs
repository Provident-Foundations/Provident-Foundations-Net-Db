namespace NetDb.Management.Studio.MainUI;

/// <summary>
/// Provides file selection dialogs for creating and opening databases.
/// </summary>
internal static class DatabaseFileDialogs
{
    public static string? SelectNewDatabase(IWin32Window owner)
    {
        using SaveFileDialog dialog = new SaveFileDialog
        {
            Title = "Create NetDB database",
            Filter = "NetDB databases (*.netdb)|*.netdb|All files (*.*)|*.*",
            DefaultExt = "netdb",
            AddExtension = true,
            OverwritePrompt = false,
            AddToRecent = true,
            AutoUpgradeEnabled = true,
            SupportMultiDottedExtensions = true
        };
        return dialog.ShowDialog(owner) == DialogResult.OK ? dialog.FileName : null;
    }

    public static string? SelectExistingDatabase(IWin32Window owner)
    {
        using OpenFileDialog dialog = new OpenFileDialog
        {
            Title = "Open NetDB database",
            Filter = "NetDB databases (*.netdb)|*.netdb|All files (*.*)|*.*",
            DefaultExt = "netdb",
            AddExtension = true,
            AddToRecent = true,
            AutoUpgradeEnabled = true,
            SupportMultiDottedExtensions = true,
            CheckFileExists = true,
            CheckPathExists = true,
            Multiselect = false
        };
        return dialog.ShowDialog(owner) == DialogResult.OK ? dialog.FileName : null;
    }
}
