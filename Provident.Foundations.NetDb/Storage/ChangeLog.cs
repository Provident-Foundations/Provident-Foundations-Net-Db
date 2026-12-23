using System.Buffers.Binary;
using System.Data;

namespace Provident.Foundations.NetDb.Storage;

/// <summary>
/// The change log of a database kept in a file (<see cref="FileDatabaseStore"/>): a file to which each committed write's row
/// changes are appended before the write is accepted, so they survive a crash between checkpoints.
/// </summary>
/// <remarks>
/// <para>
/// Layout: a run of records, each <c>int32 length, uint32 crc32, payload[length]</c>, little-endian,
/// where the payload is <see cref="DataTableInstanceWriter.WriteChanges"/>'s and the CRC-32 is the
/// common one (polynomial 0xEDB88320) of the payload. Records are numbered by the sequence inside
/// them, one after another. A checkpoint saves the tables with the sequence of the last record
/// their rows include, then empties the log; should the log not be emptied, its records up to that
/// sequence are skipped on replay.
/// </para>
/// <para>
/// An incomplete final record is discarded during recovery. A complete record with an invalid
/// checksum is reported as corruption and the log is left intact.
/// </para>
/// <para>
/// The file may be open in several processes. The owning store's process-wide writer mutex serializes
/// replay, append and checkpoint operations. Each handle is used only under that database's lock.
/// </para>
/// </remarks>
internal sealed class ChangeLog : IDisposable
{
    /// <summary>
    /// The CRC-32 of each byte value, for <see cref="Crc32"/>.
    /// </summary>
    private static readonly uint[] CrcTable = Enumerable.Range(0, 256).Select(n =>
    {
        uint c = (uint)n;
        for (int k = 0; k < 8; k++)
        {
            c = (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1;
        }

        return c;
    }).ToArray();

    private readonly FileStream _file;

    /// <summary>
    /// Opens or creates the log for shared access; writers are serialized by the store mutex.
    /// </summary>
    /// <param name="path">The log's file name.</param>
    /// <exception cref="IOException">
    /// The file is open elsewhere or cannot be opened.
    /// </exception>
    public ChangeLog(string path)
        : this(new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.ReadWrite, 1 << 16))
    {
    }

    internal ChangeLog(FileStream file) => this._file = file;

    /// <summary>
    /// The sequence of the last record written or replayed.
    /// </summary>
    public long Sequence
    {
        get; private set;
    }

    /// <summary>
    /// The log's length in bytes.
    /// </summary>
    public long Length => _file.Length;

    /// <summary>
    /// The number of incomplete trailing bytes removed during recovery.
    /// </summary>
    public long DiscardedTailBytes
    {
        get; private set;
    }

    /// <summary>
    /// Gets or sets whether to request a disk flush for each record before the write is accepted.
    /// The default is true. When false, records are flushed to the operating system without requesting
    /// a disk flush. Actual power-loss durability depends on the operating system and storage hardware.
    /// </summary>
    public bool SyncToDisk { get; set; } = true;

    /// <summary>
    /// Applies the records after <paramref name="after"/> to <paramref name="set"/>, and discards an
    /// incomplete tail. A corrupt length can be indistinguishable from an incomplete record.
    /// </summary>
    /// <param name="set">The tables as the last checkpoint saved them, with constraints off.</param>
    /// <param name="after">The checkpoint's sequence.</param>
    /// <exception cref="InvalidDataException">
    /// A record does not follow the one before it, or does not match the tables.
    /// </exception>
    public void Replay(DataSet set, long after)
    {
        Sequence = after;
        _file.Position = 0;
        Span<byte> header = stackalloc byte[8];
        long good = 0;
        while (_file.ReadAtLeast(header, header.Length, throwOnEndOfStream: false) == header.Length)
        {
            int length = BinaryPrimitives.ReadInt32LittleEndian(header);
            if (length < 12)
            {
                throw new InvalidDataException($"Invalid change-log record length at offset {good}.");
            }

            if (length > _file.Length - _file.Position)
            {
                break;
            }

            byte[] payload = new byte[length];
            _file.ReadExactly(payload);
            if (Crc32(payload) != BinaryPrimitives.ReadUInt32LittleEndian(header[4..]))
            {
                throw new InvalidDataException($"Change-log checksum mismatch at offset {good}; the log was not modified.");
            }

            long sequence = BinaryPrimitives.ReadInt64LittleEndian(payload);
            if (sequence > Sequence)
            {
                if (sequence != Sequence + 1)
                {
                    throw new InvalidDataException($"Change-log record {sequence} follows record {Sequence}; some are missing.");
                }

                using DataTableInstanceReader reader = new DataTableInstanceReader(new MemoryStream(payload));
                reader.ApplyChanges(set);
                Sequence = sequence;
            }
            good = _file.Position;
        }
        DiscardedTailBytes = _file.Length - good;
        if (DiscardedTailBytes > 0)
        {
            _file.SetLength(good);
        }

        _file.Position = good;
    }

    /// <summary>
    /// Appends a record of a write's row changes, numbered one after the last.
    /// </summary>
    /// <param name="rows">The changed rows, as <see cref="DataTableInstanceWriter.WriteChanges"/> takes them.</param>
    /// <exception cref="IOException">
    /// The record could not be written. If cleanup also fails, the log's state is unknown.
    /// </exception>
    public void Append(IReadOnlyCollection<DataRow> rows)
    {
        MemoryStream buffer = new MemoryStream();
        using (DataTableInstanceWriter writer = new DataTableInstanceWriter(buffer, leaveOpen: true))
        {
            writer.WriteChanges(Sequence + 1, rows);
        }

        ReadOnlySpan<byte> payload = buffer.GetBuffer().AsSpan(0, (int)buffer.Length);
        Span<byte> header = stackalloc byte[8];
        BinaryPrimitives.WriteInt32LittleEndian(header, payload.Length);
        BinaryPrimitives.WriteUInt32LittleEndian(header[4..], Crc32(payload));

        long start = _file.Length;
        try
        {
            _file.Position = start;
            _file.Write(header);
            _file.Write(payload);
            _file.Flush(SyncToDisk);
        }
        catch (Exception failure)
        {
            try
            {
                _file.SetLength(start);
                _file.Flush(SyncToDisk);
            }
            catch (Exception cleanupFailure)
            {
                throw new StorageStateException("The log append failed and its cleanup failed; the write outcome is unknown.",
                    new AggregateException(failure, cleanupFailure));
            }
            throw;
        }
        Sequence++;
    }

    /// <summary>
    /// Empties the log, once a checkpoint has saved everything in it.
    /// </summary>
    public void Reset()
    {
        _file.SetLength(0);
        _file.Flush(SyncToDisk);
    }

    /// <summary>
    /// Closes the log, which lets others open it.
    /// </summary>
    public void Dispose() => _file.Dispose();

    /// <summary>
    /// Computes the CRC-32 of some bytes.
    /// </summary>
    /// <param name="data">The bytes.</param>
    /// <returns>
    /// The checksum.
    /// </returns>
    private static uint Crc32(ReadOnlySpan<byte> data)
    {
        uint crc = 0xFFFFFFFF;
        foreach (byte b in data)
        {
            crc = CrcTable[(crc ^ b) & 0xFF] ^ (crc >> 8);
        }

        return ~crc;
    }
}
