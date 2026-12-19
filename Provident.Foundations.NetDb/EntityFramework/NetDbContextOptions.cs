using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Provident.Foundations.NetDb.EntityFramework;

/// <summary>
/// Represents and manages the options to be used by a <see cref="DbContext" />. You normally override
/// <see cref="DbContext.OnConfiguring(DbContextOptionsBuilder)" /> or use a <see cref="DbContextOptionsBuilder" />
/// to create instances of classes that implement this interface, they are not designed to be directly created
/// in your application code.
/// </summary>
public sealed class NetDbContextOptions : IDbContextOptions
{
    private List<NetDbOptionsExtension>? _extensions = null;

    /// <summary>
    /// Initializes a new instance of the <see cref="NetDbContextOptions"/> class.
    /// </summary>
    public NetDbContextOptions()
    {
        _extensions = new List<NetDbOptionsExtension>();
    }

    /// <summary>
    /// Gets the extensions that store the configured options.
    /// </summary>
    /// <value>
    /// An <see cref="IEnumerable{T}"/> list of <see cref="NetDbOptionsExtension"/> instances.
    /// </value>
    public IEnumerable<IDbContextOptionsExtension> Extensions
    {
        get
        {
            ObjectDisposedException.ThrowIf(_extensions is null, this);
            return _extensions;
        }
    }

    /// <summary>
    /// Gets the extension of the specified type. Returns null if no extension of the specified type is configured.
    /// </summary>
    /// <typeparam name="TExtension">
    /// The data type of the extension to get.
    /// </typeparam>
    /// <returns>
    /// The <typeparamref name="TExtension"/> extension instance, or <see langword="null" /> if none was found.
    /// </returns>
    TExtension? IDbContextOptions.FindExtension<TExtension>() where TExtension : class
    {
        return null;
    }
}
