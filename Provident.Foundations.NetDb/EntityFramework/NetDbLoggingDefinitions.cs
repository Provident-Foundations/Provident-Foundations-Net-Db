using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Provident.Foundations.NetDb.EntityFramework;

/// <summary>
/// Provides the logging definitions used by the NetDB EF Core provider.
/// </summary>
/// <remarks>
/// EF Core requires every database provider to register a <see cref="LoggingDefinitions"/> service. The provider
/// does not define any provider-specific log messages yet, so only the relational definitions are exposed.
/// </remarks>
public sealed class NetDbLoggingDefinitions : RelationalLoggingDefinitions
{
}
