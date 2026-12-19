using System.Text;

namespace NetDb.Management.Studio.Test;

public sealed class RecentFileListTests
{
    [Fact]
    public void ListPersistsMostRecentFirstWithoutDuplicatesAndWithLimit()
    {
        string directory = Path.Combine(Path.GetTempPath(), $"netdb-mru-{Guid.NewGuid():N}");
        string storage = Path.Combine(directory, "recent.dat");
        try
        {
            RecentFileList list = new RecentFileList(storage);
            list.Load();
            for (int i = 0; i < 12; i++)
            {
                list.Add(Path.Combine(directory, $"File{i}.sql"));
            }

            string promoted = Path.Combine(directory, "File5.sql");
            list.Add(promoted.ToUpperInvariant());
            list.Save();

            RecentFileList restored = new RecentFileList(storage);
            restored.Load();
            Assert.Equal(10, restored.Paths.Count);
            Assert.Equal(promoted, restored.Paths[0], ignoreCase: true);
            Assert.Equal(Path.Combine(directory, "File11.sql"), restored.Paths[1]);
            Assert.DoesNotContain(restored.Paths, path => path.EndsWith("File0.sql", StringComparison.OrdinalIgnoreCase));
            Assert.Single(restored.Paths, path => string.Equals(path, promoted, StringComparison.OrdinalIgnoreCase));
            restored.Remove(promoted);
            restored.Save();
            RecentFileList afterRemoval = new RecentFileList(storage);
            afterRemoval.Load();
            Assert.Equal(9, afterRemoval.Paths.Count);
            Assert.DoesNotContain(afterRemoval.Paths, path => string.Equals(path, promoted, StringComparison.OrdinalIgnoreCase));
        }
        finally
        {
            File.Delete(storage);
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory);
            }
        }
    }

    [Fact]
    public void CorruptListIsReportedWithoutOverwritingIt()
    {
        string path = Path.Combine(Path.GetTempPath(), $"netdb-mru-{Guid.NewGuid():N}.dat");
        byte[] corrupt = Encoding.UTF8.GetBytes("not a recent list");
        try
        {
            File.WriteAllBytes(path, corrupt);
            RecentFileList list = new RecentFileList(path);
            Assert.Throws<InvalidDataException>(() => list.Load());
            Assert.Equal(corrupt, File.ReadAllBytes(path));
            Assert.Empty(list.Paths);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
