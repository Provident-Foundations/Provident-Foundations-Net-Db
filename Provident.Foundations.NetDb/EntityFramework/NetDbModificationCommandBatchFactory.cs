using Microsoft.EntityFrameworkCore.Update;

namespace Provident.Foundations.NetDb.EntityFramework;

/// <summary>
/// Creates the command batches used to save changes through the NetDB EF Core provider.
/// </summary>
/// <param name="dependencies">
/// The batch factory dependencies.
/// </param>
public sealed class NetDbModificationCommandBatchFactory(ModificationCommandBatchFactoryDependencies dependencies)
    : IModificationCommandBatchFactory
{
    /// <inheritdoc />
    public ModificationCommandBatch Create() => new SingularModificationCommandBatch(dependencies);
}
