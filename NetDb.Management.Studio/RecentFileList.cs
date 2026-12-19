using Provident.Foundations.IO.Mru;

namespace NetDb.Management.Studio;

internal sealed class RecentFileList
{
    private const int MaximumEntries = 10;
    private readonly string _storagePath;
    private readonly MruFileEntryList _entries = new();

    public RecentFileList(string storagePath) => _storagePath = storagePath;

    public IReadOnlyList<string> Paths => _entries.Select(entry => entry.FileName!).ToArray();

    public void Load()
    {
        FileStream stream;
        try
        {
            stream = File.OpenRead(_storagePath);
        }
        catch (FileNotFoundException) { return; }
        catch (DirectoryNotFoundException) { return; }

        using (stream)
        {
            using var reader = new BinaryReader(stream, System.Text.Encoding.UTF8, leaveOpen: true);
            if (stream.Length < sizeof(int) || stream.Length > 1024 * 1024)
            {
                throw new InvalidDataException("The recent file list has an invalid size.");
            }

            int count = reader.ReadInt32();
            if (count < 0 || count > MaximumEntries)
            {
                throw new InvalidDataException("The recent file list has an invalid entry count.");
            }

            stream.Position = 0;
            var loaded = new MruFileEntryList();
            loaded.PopulateFromStream(stream);
            if (loaded.Count != count || stream.Position != stream.Length ||
                loaded.Any(entry => string.IsNullOrWhiteSpace(entry.FileName) || !Path.IsPathFullyQualified(entry.FileName)) ||
                loaded.Select(entry => entry.FileName).Distinct(StringComparer.OrdinalIgnoreCase).Count() != count)
            {
                throw new InvalidDataException("The recent file list contains invalid entries.");
            }

            _entries.Clear();
            _entries.AddRange(loaded);
        }
    }

    public void Add(string path)
    {
        string fullPath = Path.GetFullPath(path);
        _entries.RemoveAll(entry => string.Equals(entry.FileName, fullPath, StringComparison.OrdinalIgnoreCase));
        _entries.Insert(0, new MruFileEntry { FileName = fullPath });
        if (_entries.Count > MaximumEntries)
        {
            _entries.RemoveRange(MaximumEntries, _entries.Count - MaximumEntries);
        }
    }

    public void Remove(string path) => _entries.RemoveAll(entry => string.Equals(entry.FileName, path, StringComparison.OrdinalIgnoreCase));

    public void Save()
    {
        string directory = Path.GetDirectoryName(_storagePath)!;
        Directory.CreateDirectory(directory);
        string tempPath = Path.Combine(directory, $".{Guid.NewGuid():N}.tmp");
        try
        {
            using (var stream = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                _entries.SaveToStream(stream);
            }

            File.Move(tempPath, _storagePath, overwrite: true);
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }
        }
    }
}
