using System.Data;

namespace Provident.Foundations.NetDb.Storage;

/// <summary>
/// Reads and writes a whole database as one file, in <see cref="DataTableInstanceWriter"/>'s format.
/// </summary>
internal static class SnapshotFile
{
    /// <summary>
    /// Reads every table from a file.
    /// </summary>
    /// <param name="path">The file.</param>
    /// <returns>
    /// The tables, in one set, and the sequence of the last change-log record they include.
    /// </returns>
    /// <exception cref="InvalidDataException">
    /// The file is damaged, or is not a Provident Foundations NetDb file.
    /// </exception>
    public static (DataSet Set, long Sequence) Read(string path)
    {
        using DataTableInstanceReader reader = new DataTableInstanceReader(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16));
        List<DataTable> tables;
        try
        {
            tables = reader.ReadAll();
        }
        catch (EndOfStreamException failure)
        {
            throw new InvalidDataException("The database file is truncated or damaged.", failure);
        }

        return (tables.Count > 0 ? tables[0].DataSet! : new DataSet(), reader.Sequence);
    }

    /// <summary>
    /// Writes every table's current rows to a file, through a temporary file forced to disk and moved into place.
    /// </summary>
    /// <param name="path">The file.</param>
    /// <param name="tables">The tables.</param>
    /// <param name="sequence">The sequence of the last change-log record the rows include.</param>
    /// <exception cref="IOException">
    /// The file could not be written; it is as it was.
    /// </exception>
    public static void Write(string path, DataTableCollection tables, long sequence)
    {
        string temp = path + ".tmp";
        try
        {
            using (FileStream stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 16))
            {
                using (DataTableInstanceWriter writer = new DataTableInstanceWriter(stream, leaveOpen: true))
                {
                    writer.WriteAll(tables, sequence);
                }

                stream.Flush(flushToDisk: true);
            }
            File.Move(temp, path, overwrite: true);
        }
        catch
        {
            File.Delete(temp);
            throw;
        }
    }
}
