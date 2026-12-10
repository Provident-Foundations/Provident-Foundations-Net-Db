namespace Provident.Foundations.NetDb.Storage;

/// <summary>
/// Indicates that the log could not be restored to a known state after an I/O failure.
/// </summary>
internal sealed class StorageStateException(string message, Exception innerException) : IOException(message, innerException);
