namespace Provident.Foundations.NetDb.Data;

/// <summary>
/// Where a connection's database is kept: the <c>Mode</c> keyword of a connection string.
/// </summary>
public enum NetDbOpenMode
{
    /// <summary>
    /// In the file the Data Source names, created if it does not exist. The default.
    /// </summary>
    ReadWriteCreate,

    /// <summary>
    /// In memory alone, shared by every connection in the process that names the same Data Source,
    /// for as long as one of them is open.
    /// </summary>
    Memory,
}
