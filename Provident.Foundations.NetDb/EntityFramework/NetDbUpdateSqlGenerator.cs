using Microsoft.EntityFrameworkCore.Update;

namespace Provident.Foundations.NetDb.EntityFramework;

/// <summary>
/// Generates the SQL used to insert, update, and delete rows for the NetDB EF Core provider.
/// </summary>
/// <remarks>
/// The provider is not complete. The base EF Core relational SQL generation is used until NetDB-specific
/// statements are required.
/// </remarks>
public sealed class NetDbUpdateSqlGenerator : UpdateSqlGenerator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="NetDbUpdateSqlGenerator"/> class.
    /// </summary>
    /// <param name="dependencies">
    /// The update SQL generator dependencies.
    /// </param>
    public NetDbUpdateSqlGenerator(UpdateSqlGeneratorDependencies dependencies) : base(dependencies)
    {
    }
}
