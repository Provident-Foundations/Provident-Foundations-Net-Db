using Microsoft.EntityFrameworkCore.Metadata.Conventions;
using Microsoft.EntityFrameworkCore.Metadata.Conventions.Infrastructure;

namespace Provident.Foundations.NetDb.EntityFramework;

/// <summary>
/// Builds the convention set for the NetDB provider, including the relational conventions that create the
/// relational model (table and column mappings) required for query translation.
/// </summary>
/// <param name="dependencies">The core convention dependencies.</param>
/// <param name="relationalDependencies">The relational convention dependencies.</param>
public sealed class NetDbConventionSetBuilder(
    ProviderConventionSetBuilderDependencies dependencies,
    RelationalConventionSetBuilderDependencies relationalDependencies)
    : RelationalConventionSetBuilder(dependencies, relationalDependencies)
{
}
