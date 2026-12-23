using System.Security.Cryptography;
using System.Text;

namespace Provident.Foundations.NetDb.Storage;

/// <summary>
/// Serializes file-backed database updates across processes.
/// </summary>
internal sealed class InterProcessWriterLock : IDisposable
{
    private readonly Mutex _mutex;

    public InterProcessWriterLock(string databasePath)
    {
        string path = Path.GetFullPath(databasePath);
        if (OperatingSystem.IsWindows() || OperatingSystem.IsMacOS())
        {
            path = path.ToUpperInvariant();
        }
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(path));
        string name = "Provident.Foundations.NetDb." + Convert.ToHexString(hash);
        _mutex = new Mutex(false, name);
    }

    public IDisposable Acquire(CancellationToken cancellationToken = default)
    {
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                if (_mutex.WaitOne(TimeSpan.FromMilliseconds(50)))
                {
                    break;
                }
            }
            catch (AbandonedMutexException)
            {
                break;
            }
        }

        return new Lease(this);
    }

    public void Dispose() => _mutex.Dispose();

    private void Release() => _mutex.ReleaseMutex();

    private sealed class Lease(InterProcessWriterLock owner) : IDisposable
    {
        private InterProcessWriterLock? _owner = owner;

        public void Dispose() => Interlocked.Exchange(ref _owner, null)?.Release();
    }
}
