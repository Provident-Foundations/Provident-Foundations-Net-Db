using NetDb.Management.Studio.MainUI;

namespace NetDb.Management.Studio;

/// <summary>
/// Starts the management studio application.
/// </summary>
internal static class Program
{
    #region Private Methods / Functions
    /// <summary>
    /// The main entry point for the application.
    /// </summary>
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        try
        {
            NetDbFileAssociation.Register();
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or IOException or InvalidOperationException or System.Runtime.InteropServices.ExternalException)
        {
            MessageBox.Show($"Could not register the .netdb file type for this user. You can still open databases from Studio.\n\n{ex.Message}",
                "NetDb Management Studio", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        using var main = new MainDialog();
        if (args.Length == 1)
        {
            main.Shown += async (_, _) =>
            {
                try
                {
                    await main.OpenStartupDatabaseAsync(args[0]);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(main, $"Could not open the database.\n\n{ex.Message}",
                        "NetDb Management Studio", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };
        }
        else if (args.Length > 1)
        {
            MessageBox.Show("Specify only one database file when starting Studio.",
                "NetDb Management Studio", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        Application.Run(main);
    }
    #endregion
}
