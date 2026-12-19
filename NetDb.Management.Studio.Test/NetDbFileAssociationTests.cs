using System.Reflection;
using System.Runtime.ExceptionServices;
using Microsoft.Win32;
using NetDb.Management.Studio.MainUI;
using Provident.Foundations.NetDb;

namespace NetDb.Management.Studio.Test;

public sealed class NetDbFileAssociationTests
{
    private static void WithClasses(Action<RegistryKey> action)
    {
        string path = @"Software\NetDbAssociationTest-" + Guid.NewGuid().ToString("N");
        try
        {
            using RegistryKey classes = Registry.CurrentUser.CreateSubKey(path, writable: true);
            action(classes);
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(path, throwOnMissingSubKey: false);
        }
    }

    [Fact]
    public void Registration_CreatesTypeHandlerAndDefaultAndIsIdempotent()
    {
        WithClasses(classes =>
        {
            const string executable = @"C:\Program Files\NetDb Studio\Studio.exe";
            Assert.True(NetDbFileAssociation.Register(classes, null, false, executable, null));
            using RegistryKey extension = classes.OpenSubKey(".netdb")!;
            using RegistryKey type = classes.OpenSubKey(NetDbFileAssociation.ProgId)!;
            using RegistryKey openWith = extension.OpenSubKey("OpenWithProgids")!;
            using RegistryKey command = type.OpenSubKey(@"shell\open\command")!;
            using RegistryKey icon = type.OpenSubKey("DefaultIcon")!;
            Assert.Equal(NetDbFileAssociation.ProgId, extension.GetValue(null));
            Assert.Equal("NetDB file", type.GetValue(null));
            Assert.Contains(NetDbFileAssociation.ProgId, openWith.GetValueNames());
            Assert.Equal(RegistryValueKind.None, openWith.GetValueKind(NetDbFileAssociation.ProgId));
            Assert.Equal("\"C:\\Program Files\\NetDb Studio\\Studio.exe\" \"%1\"", command.GetValue(null));
            Assert.Equal("\"C:\\Program Files\\NetDb Studio\\Studio.exe\",0", icon.GetValue(null));
            Assert.False(NetDbFileAssociation.Register(classes, NetDbFileAssociation.ProgId, false, executable, null));
            Assert.True(NetDbFileAssociation.Register(classes, NetDbFileAssociation.ProgId, false, @"C:\New\Studio.exe", null));
            Assert.Equal("\"C:\\New\\Studio.exe\" \"%1\"", command.GetValue(null));
        });
    }

    [Theory]
    [InlineData("Other.Database", false)]
    [InlineData(null, true)]
    public void Registration_PreservesExistingDefaultOrUserChoice(string? existingDefault, bool hasUserChoice)
    {
        WithClasses(classes =>
        {
            using RegistryKey extension = classes.CreateSubKey(".netdb");
            if (existingDefault is not null)
            {
                extension.SetValue(null, existingDefault);
            }
            Assert.True(NetDbFileAssociation.Register(classes, existingDefault, hasUserChoice, @"C:\Studio.exe", null));
            Assert.Equal(existingDefault, extension.GetValue(null));
            using RegistryKey openWith = extension.OpenSubKey("OpenWithProgids")!;
            Assert.Contains(NetDbFileAssociation.ProgId, openWith.GetValueNames());
        });
    }

    [Fact]
    public void Registration_QuotesDotnetHostAndAssembly()
    {
        WithClasses(classes =>
        {
            NetDbFileAssociation.Register(classes, null, false, @"C:\Program Files\dotnet\dotnet.exe", @"C:\NetDb Studio\Studio.dll");
            using RegistryKey command = classes.OpenSubKey(NetDbFileAssociation.ProgId + @"\shell\open\command")!;
            Assert.Equal("\"C:\\Program Files\\dotnet\\dotnet.exe\" \"C:\\NetDb Studio\\Studio.dll\" \"%1\"", command.GetValue(null));
        });
    }

    [Fact]
    public void StartupOpen_LoadsTheExistingDatabase()
    {
        string path = Path.Combine(Path.GetTempPath(), $"NetDb startup {Guid.NewGuid():N}.netdb");
        string sqlPath = Path.Combine(Path.GetTempPath(), $"NetDb recent {Guid.NewGuid():N}.sql");
        string recentDirectory = Path.Combine(Path.GetTempPath(), $"NetDb recent {Guid.NewGuid():N}");
        try
        {
            File.WriteAllText(sqlPath, "SELECT * FROM StartupTest;");
            using (Database db = new Database(path))
            {
                db.Execute("CREATE TABLE StartupTest (Id INT PRIMARY KEY)");
                db.Checkpoint();
            }
            Exception? error = null;
            Thread thread = new Thread(() =>
            {
                using MainDialog main = new MainDialog(recentDirectory) { StartPosition = FormStartPosition.Manual, Location = new Point(-12000, 100), ShowInTaskbar = false };
                main.Shown += async (_, _) =>
                {
                    try
                    {
                        await main.OpenStartupDatabaseAsync(path);
                        global::NetDb.Management.Studio.MainUI.DatabaseInstanceManager manager = (DatabaseInstanceManager)typeof(MainDialog).GetField("_dbManager", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(main)!;
                        Assert.True(manager.IsOpen);
                        Assert.Equal(path, manager.DatabaseFileName);
                        Assert.Contains("StartupTest", manager.Database!.TableNames);
                        global::System.Windows.Forms.ToolStripMenuItem dbMenu = (ToolStripMenuItem)typeof(MainDialog).GetField("_recentDatabasesMenu", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(main)!;
                        global::System.Windows.Forms.MenuStrip mainMenu = (MenuStrip)typeof(MainDialog).GetField("MainMenu", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(main)!;
                        dbMenu.ShowDropDown();
                        Assert.Single(dbMenu.DropDownItems.Cast<ToolStripItem>());
                        dbMenu.DropDownItems[0].PerformClick();
                        for (int attempt = 0; attempt < 100 && !mainMenu.Enabled; attempt++)
                        {
                            await Task.Delay(50);
                        }

                        Assert.True(mainMenu.Enabled, "Reopening the recent database did not finish.");
                        Assert.True(manager.IsOpen);
                        Assert.Equal(path, manager.DatabaseFileName);
                        global::NetDb.Management.Studio.QueryDialogManager queries = (QueryDialogManager)typeof(MainDialog).GetField("_queries", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(main)!;
                        queries.OpenSqlFile(sqlPath);
                        Assert.NotNull(queries.ActiveQuery);
                        Assert.True(queries.ActiveQuery.Save(false));
                        queries.ActiveQuery.Close();
                        global::System.Windows.Forms.ToolStripMenuItem menu = (ToolStripMenuItem)typeof(MainDialog).GetField("_recentSqlMenu", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(main)!;
                        menu.ShowDropDown();
                        Assert.Single(menu.DropDownItems.Cast<ToolStripItem>());
                        menu.DropDownItems[0].PerformClick();
                        Assert.NotNull(queries.ActiveQuery);
                        Assert.Contains("StartupTest", queries.ActiveQuery.SelectedSql);
                    }
                    catch (Exception ex)
                    {
                        error = ex;
                    }
                    finally
                    {
                        main.Close();
                    }
                };
                Application.Run(main);
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();
            if (error is not null)
            {
                ExceptionDispatchInfo.Capture(error).Throw();
            }

            RecentFileList databases = new RecentFileList(Path.Combine(recentDirectory, "recent-databases.dat"));
            RecentFileList sqlFiles = new RecentFileList(Path.Combine(recentDirectory, "recent-sql.dat"));
            databases.Load();
            sqlFiles.Load();
            Assert.Equal(path, Assert.Single(databases.Paths));
            Assert.Equal(sqlPath, Assert.Single(sqlFiles.Paths));
        }
        finally
        {
            File.Delete(path);
            File.Delete(path + ".log");
            File.Delete(sqlPath);
            File.Delete(Path.Combine(recentDirectory, "recent-databases.dat"));
            File.Delete(Path.Combine(recentDirectory, "recent-sql.dat"));
            if (Directory.Exists(recentDirectory))
            {
                Directory.Delete(recentDirectory);
            }
        }
    }
}
