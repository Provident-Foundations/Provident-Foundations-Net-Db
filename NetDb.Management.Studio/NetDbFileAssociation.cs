using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace NetDb.Management.Studio;

/// <summary>Registers Studio as a per-user handler for NetDb files.</summary>
internal static class NetDbFileAssociation
{
    internal const string Extension = ".netdb";
    internal const string ProgId = "ProvidentFoundations.NetDb.Database";
    private const string ClassesPath = @"Software\Classes";
    private const string UserChoicePath = @"Software\Microsoft\Windows\CurrentVersion\Explorer\FileExts\.netdb\UserChoice";

    internal static void Register()
    {
        string executable = Environment.ProcessPath ?? throw new InvalidOperationException("The application executable path is unavailable.");
        string? assembly = null;
        if (string.Equals(Path.GetFileNameWithoutExtension(executable), "dotnet", StringComparison.OrdinalIgnoreCase))
        {
            assembly = Assembly.GetEntryAssembly()?.Location;
            if (string.IsNullOrEmpty(assembly))
            {
                throw new InvalidOperationException("The application assembly path is unavailable.");
            }
        }

        using RegistryKey classes = Registry.CurrentUser.CreateSubKey(ClassesPath, writable: true);
        using RegistryKey? existingExtension = Registry.ClassesRoot.OpenSubKey(Extension);
        using RegistryKey? userChoice = Registry.CurrentUser.OpenSubKey(UserChoicePath);
        string? existingDefault = existingExtension?.GetValue(null) as string;
        bool hasUserChoice = !string.IsNullOrWhiteSpace(userChoice?.GetValue("ProgId") as string);
        if (Register(classes, existingDefault, hasUserChoice, executable, assembly))
        {
            SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);
        }
    }

    internal static bool Register(RegistryKey classes, string? existingDefault, bool hasUserChoice, string executable, string? assembly)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(executable);
        string command = $"\"{executable}\"" + (assembly is null ? "" : $" \"{assembly}\"") + " \"%1\"";
        bool changed = false;
        using (RegistryKey type = classes.CreateSubKey(ProgId, writable: true))
        {
            changed |= SetString(type, null, "NetDB file");
            using RegistryKey icon = type.CreateSubKey("DefaultIcon", writable: true);
            changed |= SetString(icon, null, $"\"{executable}\",0");
            using RegistryKey open = type.CreateSubKey(@"shell\open\command", writable: true);
            changed |= SetString(open, null, command);
        }
        using (RegistryKey extension = classes.CreateSubKey(Extension, writable: true))
        {
            using RegistryKey openWith = extension.CreateSubKey("OpenWithProgids", writable: true);
            if (!openWith.GetValueNames().Contains(ProgId, StringComparer.OrdinalIgnoreCase))
            {
                openWith.SetValue(ProgId, Array.Empty<byte>(), RegistryValueKind.None);
                changed = true;
            }
            if (!hasUserChoice && string.IsNullOrWhiteSpace(existingDefault))
            {
                changed |= SetString(extension, null, ProgId);
            }
        }
        return changed;
    }

    private static bool SetString(RegistryKey key, string? name, string value)
    {
        if (key.GetValue(name) is string existing && existing == value)
        {
            return false;
        }
        key.SetValue(name, value, RegistryValueKind.String);
        return true;
    }

    [DllImport("shell32.dll")]
    private static extern void SHChangeNotify(uint eventId, uint flags, IntPtr item1, IntPtr item2);
}
