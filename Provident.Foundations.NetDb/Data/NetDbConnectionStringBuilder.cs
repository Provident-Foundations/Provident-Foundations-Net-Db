using System.Data.Common;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace Provident.Foundations.NetDb.Data;

/// <summary>
/// Builds and reads NetDb connection strings.
/// </summary>
/// <remarks>
/// <code>
/// Data Source=orders.netdb                   a file, created if missing, shared within the process
/// Data Source=:memory:                       a private database in memory, gone when the connection closes
/// Data Source=scratch;Mode=Memory            a database in memory, shared by name while any connection is open
/// </code>
/// Keywords ignore case. <c>DataSource</c> and <c>Filename</c> are other names for <c>Data Source</c>.
/// Any other keyword is refused, so a typing mistake cannot pass unnoticed.
/// </remarks>
public sealed class NetDbConnectionStringBuilder : DbConnectionStringBuilder
{
    private const string DataSourceKeyword = "Data Source";
    private const string ModeKeyword = "Mode";

    /// <summary>
    /// The keywords and their other names, each mapped to the name it is stored under.
    /// </summary>
    private static readonly Dictionary<string, string> Keywords = new(StringComparer.OrdinalIgnoreCase)
    {
        [DataSourceKeyword] = DataSourceKeyword,
        ["DataSource"] = DataSourceKeyword,
        ["Filename"] = DataSourceKeyword,
        [ModeKeyword] = ModeKeyword,
    };

    /// <summary>
    /// Makes an empty connection string.
    /// </summary>
    public NetDbConnectionStringBuilder()
    {
    }

    /// <summary>
    /// Reads a connection string.
    /// </summary>
    /// <param name="connectionString">The connection string, or null for an empty one.</param>
    /// <exception cref="ArgumentException">
    /// It is malformed, or holds an unknown keyword or a <c>Mode</c> that is not a <see cref="NetDbOpenMode"/>.
    /// </exception>
    public NetDbConnectionStringBuilder(string? connectionString) => ConnectionString = connectionString ?? "";

    /// <summary>
    /// The file that keeps the database, <c>:memory:</c> for a private database in memory, or the
    /// name of a shared one in memory; empty when not given.
    /// </summary>
    public string DataSource
    {
        get => (string)this[DataSourceKeyword];
        set => this[DataSourceKeyword] = value;
    }

    /// <summary>
    /// Where the database is kept; <see cref="NetDbOpenMode.ReadWriteCreate"/> when not given.
    /// </summary>
    public NetDbOpenMode Mode
    {
        get => (NetDbOpenMode)this[ModeKeyword];
        set => this[ModeKeyword] = value;
    }

    /// <summary>
    /// Gets or sets a keyword's value.
    /// </summary>
    /// <param name="keyword">The keyword, or one of its other names, in any case.</param>
    /// <returns>
    /// The value: a <see cref="string"/> for Data Source, a <see cref="NetDbOpenMode"/> for Mode;
    /// the default when it is not given.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// The keyword is unknown, or a Mode is not a <see cref="NetDbOpenMode"/>.
    /// </exception>
    [AllowNull]
    public override object this[string keyword]
    {
        get
        {
            string key = Canonical(keyword);
            object? value = base.TryGetValue(key, out object? stored) ? stored : null;
            return key == ModeKeyword ? ParseMode(value) : value as string ?? "";
        }
        set
        {
            string key = Canonical(keyword);
            if (value is null)
            {
                base.Remove(key);
            }
            else
            {
                base[key] = key == ModeKeyword ? ParseMode(value).ToString() : Convert.ToString(value, CultureInfo.InvariantCulture)!;
            }
        }
    }

    /// <inheritdoc/>
    public override bool ContainsKey(string keyword) => Keywords.TryGetValue(keyword, out string? key) && base.ContainsKey(key);

    /// <inheritdoc/>
    public override bool Remove(string keyword) => Keywords.TryGetValue(keyword, out string? key) && base.Remove(key);

    /// <inheritdoc/>
    public override bool TryGetValue(string keyword, [NotNullWhen(true)] out object? value)
    {
        value = Keywords.ContainsKey(keyword) ? this[keyword] : null;
        return value is not null;
    }

    /// <summary>
    /// Finds the name a keyword is stored under.
    /// </summary>
    /// <param name="keyword">The keyword, or one of its other names.</param>
    /// <returns>
    /// Its stored name.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// The keyword is unknown.
    /// </exception>
    private static string Canonical(string keyword) => Keywords.TryGetValue(keyword, out string? key)
        ? key
        : throw new ArgumentException($"Connection string keyword '{keyword}' is not supported; use Data Source or Mode.", nameof(keyword));

    /// <summary>
    /// Reads a Mode.
    /// </summary>
    /// <param name="value">The mode, as a <see cref="NetDbOpenMode"/> or its name in any case; null for the default.</param>
    /// <returns>
    /// The mode.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// The value names no mode.
    /// </exception>
    private static NetDbOpenMode ParseMode(object? value) => value switch
    {
        null => NetDbOpenMode.ReadWriteCreate,
        NetDbOpenMode mode when Enum.IsDefined(mode) => mode,
        string text when Enum.TryParse(text, ignoreCase: true, out NetDbOpenMode mode) && Enum.IsDefined(mode) => mode,
        _ => throw new ArgumentException($"Mode '{value}' is not supported; use ReadWriteCreate or Memory.", nameof(value)),
    };
}
