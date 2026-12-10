namespace Provident.Foundations.NetDb.Data;

/// <summary>
/// The databases that connections share, by file or by name, each open while any connection uses it.
/// </summary>
/// <remarks>
/// A file can be open in only one <see cref="Database"/> at a time, so every connection to it in
/// the process must share that one. The last connection to leave disposes it, which saves the file.
/// </remarks>
internal static class SharedDatabases
{
    /// <summary>
    /// The open databases and how many connections use each, by key. File keys ignore case except
    /// on Linux, as the file systems do.
    /// </summary>
    private static readonly Dictionary<string, (Database Database, int Users)> Open =
        new(OperatingSystem.IsLinux() ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase);

    private static readonly Lock Gate = new();

    /// <summary>
    /// Joins the database of a key, opening it if no connection uses it.
    /// </summary>
    /// <param name="key">The key: <c>file:</c> and a full path, or <c>memory:</c> and a name.</param>
    /// <param name="open">Opens the database when it is not open.</param>
    /// <returns>
    /// The database. Pair each call with one of <see cref="Release"/>.
    /// </returns>
    /// <exception cref="IOException">
    /// The file could not be opened.
    /// </exception>
    /// <exception cref="InvalidDataException">
    /// The file is damaged.
    /// </exception>
    public static Database Acquire(string key, Func<Database> open)
    {
        lock (Gate)
        {
            (Database database, int users) = Open.TryGetValue(key, out var entry) ? entry : (open(), 0);
            Open[key] = (database, users + 1);
            return database;
        }
    }

    /// <summary>
    /// Leaves the database of a key, disposing it when no connection is left.
    /// </summary>
    /// <remarks>
    /// Disposing happens under the registry's lock, so a connection opening the same file meanwhile
    /// waits for the file to be released instead of failing to open it.
    /// </remarks>
    /// <param name="key">The key given to <see cref="Acquire"/>.</param>
    public static void Release(string key)
    {
        lock (Gate)
        {
            (Database database, int users) = Open[key];
            if (users > 1)
            {
                Open[key] = (database, users - 1);
                return;
            }
            Open.Remove(key);
            database.Dispose();
        }
    }
}
