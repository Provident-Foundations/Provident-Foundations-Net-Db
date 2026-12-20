using System.Data;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;

namespace Provident.Foundations.NetDb.Data;

/// <summary>
/// A connection to a NetDb database, through which ADO.NET code, and libraries built on it such as
/// Dapper, run SQL as they would against SQLite or SQL Server.
/// </summary>
/// <remarks>
/// <para>
/// A connection either opens the database its <see cref="ConnectionString"/> names (see
/// <see cref="NetDbConnectionStringBuilder"/>), or wraps a <see cref="Provident.Foundations.NetDb.Database"/> that the
/// caller made and keeps. Connections to the same file or shared name in one process share one
/// database, which closes, saving its file, when the last of them closes.
/// </para>
/// <para>
/// Like other ADO.NET connections, a connection is for one thread at a time; the database behind it
/// is thread-safe, so give each thread its own connection. Each command is one write, or a read
/// alongside other readers. See <see cref="ITransactionalDatabase"/> for write failure behavior.
/// Transactions spanning several commands are not supported: <see cref="DbConnection.BeginTransaction()"/>
/// throws.
/// </para>
/// </remarks>
public sealed class NetDbConnection : DbConnection
{
    /// <summary>
    /// The database the caller gave, which the connection never disposes; null when the connection
    /// string names the database.
    /// </summary>
    private Provident.Foundations.NetDb.Database? _given;

    /// <summary>
    /// The database while the connection is open.
    /// </summary>
    private Provident.Foundations.NetDb.Database? open;

    /// <summary>
    /// Lets go of <see cref="open"/> when the connection closes; null when there is nothing to let go of.
    /// </summary>
    private Action? _release;

    private string _connectionString = "";

    /// <summary>
    /// Makes a closed connection with no connection string.
    /// </summary>
    public NetDbConnection()
    {
    }

    /// <summary>
    /// Makes a closed connection to the database a connection string names.
    /// </summary>
    /// <param name="connectionString">The connection string; see <see cref="NetDbConnectionStringBuilder"/>.</param>
    public NetDbConnection(string? connectionString) => ConnectionString = connectionString;

    /// <summary>
    /// Makes a closed connection to a database the caller keeps, and disposes, itself.
    /// </summary>
    /// <param name="database">The database.</param>
    public NetDbConnection(Provident.Foundations.NetDb.Database database) => _given = database;

    /// <summary>
    /// The connection string. Setting it lets go of a database given to the constructor.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// It is set while the connection is open.
    /// </exception>
    [AllowNull]
    public override string ConnectionString
    {
        get => _connectionString;
        set
        {
            if (State != ConnectionState.Closed)
            {
                throw new InvalidOperationException("The connection string cannot change while the connection is open.");
            }

            _connectionString = value ?? "";
            _given = null;
        }
    }

    /// <summary>
    /// The database's name, which is always <c>main</c>: a connection reaches one database.
    /// </summary>
    public override string Database => "main";

    /// <summary>
    /// The database's file as a full path when open, or as the connection string gives it when
    /// closed; <c>:memory:</c> or the shared name for a database in memory.
    /// </summary>
    public override string DataSource => (open ?? _given)?.FileName ?? (_given is not null ? ":memory:" : Source().DataSource);

    /// <summary>
    /// The version of NetDb.
    /// </summary>
    public override string ServerVersion => typeof(NetDbConnection).Assembly.GetName().Version?.ToString() ?? "1.0";

    /// <inheritdoc/>
    public override ConnectionState State => open is null ? ConnectionState.Closed : ConnectionState.Open;

    /// <summary>
    /// The database the connection is open on; null while it is closed.
    /// </summary>
    /// <remarks>
    /// For what ADO.NET does not reach: the schema methods, <see cref="Provident.Foundations.NetDb.Database.Read{T}"/>,
    /// <see cref="Provident.Foundations.NetDb.Database.Write{T}"/> and the file settings. It belongs to the connection, or
    /// to whoever gave it, and must not be disposed through here.
    /// </remarks>
    public Provident.Foundations.NetDb.Database? InnerDatabase => open;

    /// <inheritdoc/>
    protected override DbProviderFactory DbProviderFactory => NetDbProviderFactory.Instance;

    /// <summary>
    /// Opens the connection: joins or opens the database it names, or takes the one it was given.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// The connection is already open, or the connection string names no Data Source.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// The connection string is malformed or holds an unknown keyword.
    /// </exception>
    /// <exception cref="IOException">
    /// The file is open in another process, or cannot be opened.
    /// </exception>
    /// <exception cref="InvalidDataException">
    /// The file is damaged, or is not a NetDb file.
    /// </exception>
    public override void Open()
    {
        if (open is not null && _given is not null)
        {
            throw new InvalidOperationException("The connection is already open.");
        }

        if (_given is not null)
        {
            open = _given;
        }
        else
        {
            NetDbConnectionStringBuilder source = Source();
            string name = source.DataSource;
            if (name == ":memory:" || (name.Length == 0 && source.Mode == NetDbOpenMode.Memory))
            {
                Provident.Foundations.NetDb.Database database = new();
                (open, _release) = (database, database.Dispose);
            }
            else if (name.Length == 0)
            {
                throw new InvalidOperationException("The connection string needs a Data Source: a file, or :memory:.");
            }
            else
            {
                string key = source.Mode == NetDbOpenMode.Memory ? "memory:" + name : "file:" + Path.GetFullPath(name);
                open = SharedDatabases.Acquire(key, () => source.Mode == NetDbOpenMode.Memory
                    ? new Provident.Foundations.NetDb.Database()
                    : new Provident.Foundations.NetDb.Database(name));
                _release = () => SharedDatabases.Release(key);
            }
        }
        OnStateChange(new StateChangeEventArgs(ConnectionState.Closed, ConnectionState.Open));
    }

    /// <summary>
    /// Closes the connection, letting go of its database; the last connection to a file saves and
    /// releases it. Closing a closed connection does nothing.
    /// </summary>
    public override void Close()
    {
        if (open is null)
        {
            return;
        }

        Action? leave = _release;
        (open, _release) = (null, null);
        leave?.Invoke();
        OnStateChange(new StateChangeEventArgs(ConnectionState.Open, ConnectionState.Closed));
    }

    /// <summary>
    /// Accepts only <c>main</c>, the one database a connection reaches.
    /// </summary>
    /// <param name="databaseName">The database's name.</param>
    /// <exception cref="NotSupportedException">
    /// The name is not <c>main</c>.
    /// </exception>
    public override void ChangeDatabase(string databaseName)
    {
        if (!databaseName.Equals("main", StringComparison.OrdinalIgnoreCase))
        {
            throw new NotSupportedException("A NetDb connection reaches one database, main; open another connection for another database.");
        }
    }

    /// <summary>
    /// Makes a command that runs on this connection.
    /// </summary>
    /// <returns>
    /// The command.
    /// </returns>
    public new NetDbCommand CreateCommand() => new() { Connection = this };

    /// <inheritdoc/>
    protected override DbCommand CreateDbCommand() => CreateCommand();

    /// <summary>
    /// Refuses: transactions spanning several commands are not supported yet. Each command is
    /// already all or nothing on its own, and a script of several statements is one write.
    /// </summary>
    /// <param name="isolationLevel">The isolation level asked for.</param>
    /// <returns>
    /// Nothing; it always throws.
    /// </returns>
    /// <exception cref="NotSupportedException">
    /// Always.
    /// </exception>
    protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel) =>
        throw new NotSupportedException(
            "NetDb does not support transactions across commands yet; each command, and each multi-statement script, is already all or nothing.");

    /// <summary>
    /// Gets the database of an open connection, for its commands.
    /// </summary>
    /// <returns>
    /// The database.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The connection is closed.
    /// </exception>
    internal Provident.Foundations.NetDb.Database RequireOpen() => open ?? throw new InvalidOperationException("The connection is not open; call Open first.");

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Close();
        }

        base.Dispose(disposing);
    }

    /// <summary>
    /// Reads the connection string.
    /// </summary>
    /// <returns>
    /// Its keywords.
    /// </returns>
    private NetDbConnectionStringBuilder Source() => new(_connectionString);
}
