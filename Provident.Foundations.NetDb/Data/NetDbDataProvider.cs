using Provident.Foundations.Abstractions;
using Provident.Foundations.Common;
using Provident.Foundations.NetDb.Syntax;
using Provident.Foundations.NetDb.Syntax.Statements;
using System.Data;

namespace Provident.Foundations.NetDb.Data
{
#pragma warning disable S6966 // Await-able method should be used

    /// <summary>
    /// Implements data access operations for NetDB databases.
    /// </summary>
    /// <remarks>
    /// This class encapsulates the NetDB operations for connecting, reading data, and executing SQL scripts.
    /// NetDB does not support stored procedures or transactions spanning multiple commands.
    /// </remarks>
    public class NetDbDataProvider : ExceptionTrackingBase
    {
        #region Private Member Declarations
        /// <summary>
        /// The connection string builder containing the connection string to use.
        /// </summary>
        private NetDbConnectionStringBuilder? _connectionString;
        #endregion

        #region Constructor / Dispose Methods		
        /// <summary>
        /// Initializes a new instance of the <see cref="NetDbDataProvider"/> class.
        /// </summary>
        /// <remarks>
        /// This is the default constructor.
        /// </remarks>
        public NetDbDataProvider()
        {
            _connectionString = new NetDbConnectionStringBuilder();
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="NetDbDataProvider"/> class.
        /// </summary>
        /// <param name="connectionString">
        /// The connection string value.
        /// </param>
        public NetDbDataProvider(string connectionString)
        {
            _connectionString = new NetDbConnectionStringBuilder(connectionString);
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="NetDbDataProvider  "/> class.
        /// </summary>
        /// <param name="connectionString">
        /// The <see cref="NetDbConnectionStringBuilder"/> containing the connection string value to use.
        /// </param>
        public NetDbDataProvider(NetDbConnectionStringBuilder connectionString)
        {
            _connectionString = new NetDbConnectionStringBuilder(connectionString.ToString());
        }

        /// <summary>
        /// Releases unmanaged and - optionally - managed resources.
        /// </summary>
        /// <param name="disposing"><c>true</c> to release both managed and unmanaged resources; <c>false</c> to release only unmanaged resources.</param>
        protected override void Dispose(bool disposing)
        {
            if (!IsDisposed && disposing)
            {
                _connectionString?.Clear();
            }

            _connectionString = null;
            base.Dispose(disposing);
        }
        #endregion

        #region Public Properties
        /// <summary>
        /// Gets the connection string value.
        /// </summary>
        /// <value>
        /// A string containing the connection data.
        /// </value>
        public string? ConnectionString
        {
            get
            {
                if (_connectionString == null)
                {
                    return null;
                }
                else
                {
                    return _connectionString.ToString();
                }
            }
            set => _connectionString = new NetDbConnectionStringBuilder(value);
        }
        #endregion

        #region Public Methods / Functions

        #region SQL Connection Object Methods
        /// <summary>
        /// Creates a disconnected version of the data source connection object to use.
        /// </summary>
        /// <returns>
        /// A disconnected <see cref="NetDbConnection"/> instance, or <b>null</b> on failure.
        /// </returns>
        public NetDbConnection? CreateConnectionInstance()
        {
            NetDbConnection? newConnection;
            try
            {
                newConnection = new NetDbConnection(ConnectionString);
            }
            catch (Exception ex)
            {
                newConnection = null;
                AddException(ex);
            }

            return newConnection;
        }

        /// <summary>
        /// Attempts to connect the specified connection object to the
        /// data source.
        /// </summary>
        /// <param name="connection">
        /// The <see cref="NetDbConnection"/> instance to use.
        /// </param>
        /// <returns>
        /// An <see cref="IOperationResult{T}"/> of <see cref="NetDbConnection"/> containing the result of the operation.
        /// </returns>
        public virtual IOperationResult<NetDbConnection> ConnectInstance(NetDbConnection? connection)
        {
            IOperationResult<NetDbConnection> result;

            if (connection == null)
            {
                result = new OperationResult<NetDbConnection>(false);
            }
            else
            {
                try
                {
                    connection.Open();
                    result = new OperationResult<NetDbConnection>(true);
                }
                catch (Exception ex)
                {
                    connection.Dispose();
                    result = new OperationResult<NetDbConnection>(ex);
                }
            }

            // Ensure the connection is referenced.
            result.DataContent = connection;

            return result;
        }

        /// <summary>
        /// Attempts to connect the specified connection object to the
        /// data source.
        /// </summary>
        /// <param name="connection">
        /// The <see cref="NetDbConnection"/> instance to use.
        /// </param>
        /// <param name="token">
        /// A <c>CancellationToken</c> to observe while waiting for the task to complete.
        /// </param>
        /// <returns>
        /// An <see cref="IOperationResult{T}"/> of <see cref="NetDbConnection"/> containing the result of the operation.
        /// </returns>
        public virtual async Task<IOperationResult<NetDbConnection>> ConnectInstanceAsync(NetDbConnection? connection, CancellationToken token)
        {
            IOperationResult<NetDbConnection> result;

            if (connection == null)
            {
                result = new OperationResult<NetDbConnection>(false);
            }
            else
            {
                try
                {
                    await connection.OpenAsync(token).ConfigureAwait(false);
                    result = new OperationResult<NetDbConnection>(true);
                }
                catch (Exception ex)
                {
                    await connection.DisposeAsync().ConfigureAwait(false);
                    result = new OperationResult<NetDbConnection>(ex);
                }
            }

            // Ensure the connection is referenced.
            result.DataContent = connection;

            return result;
        }

        /// <summary>
        /// Attempts to create a connected version of the SQL connection object to use.
        /// </summary>
        /// <returns>
        /// An <see cref="IOperationResult{T}"/> containing the connected
        /// <see cref="NetDbConnection"/> instance to use or the exception
        /// if the operation fails.
        /// </returns>
        public IOperationResult<NetDbConnection> CreateAndOpenConnection()
        {
            IOperationResult<NetDbConnection>? result;

            // Try to create the object instance.
            NetDbConnection? connection = CreateConnectionInstance();
            if (connection != null && connection.State == System.Data.ConnectionState.Open)
            {
                result = new OperationResult<NetDbConnection>(connection);
            }

            else if (connection != null)
            {
                // Attempt to establish the connection.
                result = ConnectInstance(connection);
            }
            else
            {
                result = new OperationResult<NetDbConnection>(false);
            }
            return result;
        }

        /// <summary>
        /// Attempts to create a connected version of the SQL connection object to use.
        /// </summary>
        /// <param name="token">
        /// A <c>CancellationToken</c> to observe while waiting for the task to complete.
        /// </param>
        /// <returns>
        /// An <see cref="IOperationResult{T}"/> containing the connected
        /// <see cref="NetDbConnection"/> instance to use or the exception
        /// if the operation fails.
        /// </returns>
        public virtual async Task<IOperationResult<NetDbConnection>> CreateAndOpenConnectionAsync(CancellationToken token)
        {
            IOperationResult<NetDbConnection>? result;

            // Try to create the object instance.
            NetDbConnection? connection = CreateConnectionInstance();
            if (connection != null)
            {
                // Attempt to establish the connection.
                result = await ConnectInstanceAsync(connection, token).ConfigureAwait(false);
            }
            else
            {
                result = new OperationResult<NetDbConnection>(false);
            }
            return result;
        }
        #endregion

        #region SQL Command Object Methods
        /// <summary>
        /// Creates the SQL command instance for the provided query,
        /// </summary>
        /// <param name="query">
        /// A string containing the SQL query to be executed.
        /// </param>
        /// <returns>
        /// A <see cref="IOperationResult{T}"/> containing the <see cref="NetDbCommand"/>
        /// instance.
        /// </returns>
        public IOperationResult<NetDbCommand> CreateCommandInstance(string query)
        {
            OperationResult<NetDbCommand> result;

            try
            {
                NetDbCommand command = new NetDbCommand(query);
                result = new OperationResult<NetDbCommand>(command);
            }
            catch (Exception ex)
            {
                result = new OperationResult<NetDbCommand>(ex);
            }

            return result;
        }
        /// <summary>
        /// Creates the SQL command instance.
        /// </summary>
        /// <param name="query">
        /// A string containing the SQL query to be executed.
        /// </param>
        /// <param name="parameterList">
        /// An <see cref="IEnumerable{T}"/> of <see cref="NetDbParameter"/> instances
        /// to add to the <see cref="NetDbCommand"/>.
        /// </param>
        /// <returns>
        /// An <see cref="IOperationResult{T}"/> containing the <see cref="NetDbCommand"/>
        /// instance if successful; otherwise, contains the error message.
        /// </returns>
        public IOperationResult<NetDbCommand> CreateCommandInstance(string query, IEnumerable<NetDbParameter> parameterList)
        {
            IOperationResult<NetDbCommand> result = new OperationResult<NetDbCommand>();

            NetDbCommand? command;
            try
            {
                command = new NetDbCommand(query);
                result.DataContent = command;
                result.Success = true;
            }
            catch (Exception ex)
            {
                command = null;
                result.AddException(ex);
            }

            if (command != null)
            {
                try
                {
                    command.Parameters.AddRange(parameterList.ToArray());
                }
                catch (Exception ex)
                {
                    command.Dispose();
                    result.Success = false;
                    result.DataContent = null;
                    result.AddException(ex);
                }
            }
            return result;
        }
        /// <summary>
        /// Creates the command instance.
        /// </summary>
        /// <param name="query">
        /// A string containing the SQL query to be executed.
        /// </param>
        /// <param name="createConnection">
        /// <b>true</b> to create the SQL connection instance.
        /// </param>
        /// <param name="connectionString">The connection string.</param>
        /// <param name="token">
        /// A <c>CancellationToken</c> to observe while waiting for the task to complete.
        /// </param>
        /// <returns>
        /// An <see cref="IOperationResult{T}"/> containing the <see cref="NetDbCommand"/> if successful;
        /// otherwise, contains the error message.
        /// </returns>
        public async Task<IOperationResult<NetDbCommand>> CreateCommandInstanceAsync(string query, bool createConnection, string connectionString, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(query);
            OperationResult<NetDbCommand> result;

            if (createConnection)
            {
                ArgumentNullException.ThrowIfNull(connectionString);
                IOperationResult<NetDbConnection> connectionResult;
                try
                {
                    NetDbConnection connection = new(connectionString);
                    connectionResult = await ConnectInstanceAsync(connection, token).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    result = new OperationResult<NetDbCommand>(ex);
                    return result;
                }

                if (!connectionResult.Success)
                {
                    // Store the error and exit.
                    result = new OperationResult<NetDbCommand>(false);
                    result.AddExceptions(connectionResult.Exceptions);
                }
                else
                {
                    // Create the command object using the new SQL Server connection.
                    NetDbConnection connection = connectionResult.DataContent!;
                    try
                    {
                        NetDbCommand command = new NetDbCommand(query);
                        command.Connection = connection;
                        result = new OperationResult<NetDbCommand>(command);
                    }
                    catch (Exception ex)
                    {
                        result = new OperationResult<NetDbCommand>(ex);

                        // Dispose and Close if the operation somehow fails.
                        await connection.DisposeAsync().ConfigureAwait(false);
                        await connection.CloseAsync().ConfigureAwait(false);
                    }
                }
            }
            else
            {
                result = (OperationResult<NetDbCommand>)CreateCommandInstance(query);
            }

            return result;
        }
        /// <summary>
        /// Creates the SQL command instance for the provided query to execute and the provided SQL connection instance.
        /// </summary>
        /// <param name="query">
        /// A string containing the SQL query to be executed.
        /// </param>
        /// <param name="connection">
        /// The <see cref="NetDbConnection"/> instance to attach to the command.
        /// </param>
        /// <returns>
        /// An <see cref="IOperationResult{NetDbCommand}"/> The constructed <see cref="NetDbCommand" /> instance with the
        /// maximum command timeout value, if successful; otherwise, contains the error message.
        /// </returns>
        public IOperationResult<NetDbCommand> CreateCommandInstance(string? query, NetDbConnection? connection)
        {
            OperationResult<NetDbCommand> result = new OperationResult<NetDbCommand>();

            if (!string.IsNullOrEmpty(query) && connection != null)
            {
                NetDbCommand? command = null;
                try
                {
                    command = new NetDbCommand(query, connection) { CommandTimeout = int.MaxValue };
                    result.DataContent = command;
                    result.Success = true;
                }
                catch (Exception ex)
                {
                    command?.Dispose();
                    result.Success = false;
                    result.AddException(ex);
                }
            }
            else
            {
                result.Success = false;
            }

            return result;
        }
        /// <summary>
        /// Executes the specified statements in order, stopping at the first failure.
        /// </summary>
        /// <remarks>
        /// Each statement is its own atomic NetDB command. Earlier statements remain committed if a later statement fails.
        /// </remarks>
        /// <param name="sqlStatements">
        /// The SQL statements to execute.
        /// </param>
        /// <returns>
        /// An operation result containing the total rows affected, or the execution errors.
        /// </returns>
        public IOperationResult<int> ExecuteBatch(IEnumerable<string> sqlStatements)
        {
            IOperationResult<int> result = new OperationResult<int>(false);
            int totalRowsAffected = 0;

            // Do nothing if no queries were provided.
            string[] statements = sqlStatements.ToArray();
            if (statements.Length > 0)
            {
                // Attempt to connect.
                IOperationResult<NetDbConnection> connectResult = CreateAndOpenConnection();
                if (connectResult.Success)
                {
                    NetDbConnection connection = connectResult.DataContent!;
                    NetDbCommand? command = CreateEmptyNetDbCommandInstance(connection, result);
                    if (command != null)
                    {
                        // Execute each statement in sequence.
                        bool failed = false;
                        int length = statements.Length;
                        int count = 0;
                        do
                        {
                            command.CommandText = statements[count];
                            try
                            {
                                int rowsAffected = command.ExecuteNonQuery();
                                totalRowsAffected += rowsAffected;
                            }
                            catch (Exception ex)
                            {
                                failed = true;
                                result.AddException(ex);
                                result.Success = false;
                            }

                            count++;
                        } while (count < length && !failed);

                        // Dispose.
                        Array.Clear(statements);
                        command.Dispose();

                        // Report success only when every statement completed.
                        if (!failed)
                        {
                            result.Success = true;
                            result.DataContent = totalRowsAffected;
                        }
                    }

                    // Close the connection.
                    connection.Close();
                    connection.Dispose();
                }
                else
                {
                    result.Success = false;
                    result.AddExceptions(connectResult.Exceptions);
                }

                // Dispose.
                connectResult.Dispose();
            }
            return result;
        }
        /// <summary>
        /// Asynchronously executes the specified statements in order, stopping at the first failure.
        /// </summary>
        /// <remarks>
        /// Each statement is its own atomic NetDB command. Earlier statements remain committed if a later statement fails.
        /// </remarks>
        /// <param name="sqlStatements">
        /// The SQL statements to execute, or null to do nothing.
        /// </param>
        /// <param name="token"></param>
        /// <returns>
        /// An operation result containing the total rows affected, or the execution errors.
        /// </returns>
        public async Task<IOperationResult<int>> ExecuteBatchAsync(IEnumerable<string>? sqlStatements, CancellationToken token)
        {
            IOperationResult<int> result = new OperationResult<int>(false);
            int totalRowsAffected = 0;

            if (sqlStatements != null)
            {
                // Do nothing if no queries were provided.
                string[] statements = sqlStatements.ToArray();
                if (statements.Length > 0)
                {
                    // Attempt to connect.
                    IOperationResult<NetDbConnection> connectResult = await CreateAndOpenConnectionAsync(token).ConfigureAwait(false);
                    if (connectResult.Success)
                    {
                        NetDbConnection connection = connectResult.DataContent!;
                        NetDbCommand? command = CreateEmptyNetDbCommandInstance(connection, result);
                        if (command != null)
                        {
                            // Execute each statement in sequence.
                            bool failed = false;
                            int length = statements.Length;
                            int count = 0;
                            do
                            {
                                command.CommandText = statements[count];
                                try
                                {
                                    int rowsAffected = await command.ExecuteNonQueryAsync(token).ConfigureAwait(false);
                                    totalRowsAffected += rowsAffected;
                                }
                                catch (Exception ex)
                                {
                                    failed = true;
                                    result.AddException(ex);
                                    result.Success = false;
                                }

                                count++;
                            } while (count < length && !failed);

                            // Dispose.
                            Array.Clear(statements);
                            command.Dispose();

                            // Report success only when every statement completed.
                            if (!failed)
                            {
                                result.Success = true;
                                result.DataContent = totalRowsAffected;
                            }
                        }

                        // Close the connection.
                        connection.Close();
                        connection.Dispose();
                    }
                    else
                    {
                        result.Success = false;
                        result.AddExceptions(connectResult.Exceptions);
                    }

                    // Dispose.
                    connectResult.Dispose();
                }
            }
            return result;
        }
        /// <summary>
        /// Executes each command in order, stopping at the first failure.
        /// </summary>
        /// <remarks>
        /// Each command is atomic, but NetDB does not support transactions across commands. Earlier commands remain
        /// committed if a later command fails.
        /// </remarks>
        /// <param name="commands">The NetDB commands to execute.</param>
        /// <returns>An operation result containing the total rows affected, or the execution errors.</returns>
        public IOperationResult<int> ExecuteBatch(IEnumerable<NetDbCommand>? commands)
        {
            IOperationResult<int> result = new OperationResult<int>(false);
            int totalRowsAffected = 0;

            // Do nothing if no queries were provided.
            if (commands != null)
            {
                // Attempt to connect.
                IOperationResult<NetDbConnection> connectResult = CreateAndOpenConnection();
                if (connectResult.Success)
                {
                    NetDbConnection connection = connectResult.DataContent!;
                    bool failed = false;
                    foreach (NetDbCommand command in commands)
                    {
                        NetDbConnection? previousConnection = command.Connection;
                        try
                        {
                            command.Connection = connection;
                            int rowsAffected = command.ExecuteNonQuery();
                            totalRowsAffected += rowsAffected;
                        }
                        catch (Exception ex)
                        {
                            failed = true;
                            result.AddException(ex);
                            result.Success = false;
                        }
                        finally
                        {
                            command.Connection = previousConnection;
                        }
                        if (failed)
                        {
                            break;
                        }
                    }

                    // Report success only when every command completed.
                    if (!failed)
                    {
                        result.Success = true;
                        result.DataContent = totalRowsAffected;
                    }

                    // Close the connection.
                    connection.Close();
                    connection.Dispose();
                }
                else
                {
                    result.Success = false;
                    result.AddExceptions(connectResult.Exceptions);
                }

                // Dispose.
                connectResult.Dispose();
            }

            return result;
        }
        /// <summary>
        /// Asynchronously executes each command in order, stopping at the first failure.
        /// </summary>
        /// <remarks>
        /// Each command is atomic, but NetDB does not support transactions across commands. Earlier commands remain
        /// committed if a later command fails.
        /// </remarks>
        /// <param name="commands">The NetDB commands to execute, or null to do nothing.</param>
        /// <param name="token"></param>
        /// <returns>An operation result containing the total rows affected, or the execution errors.</returns>
        public async Task<IOperationResult<int>> ExecuteBatchAsync(IEnumerable<NetDbCommand>? commands, CancellationToken token)
        {
            IOperationResult<int> result = new OperationResult<int>(false);
            int totalRowsAffected = 0;

            // Do nothing if no queries were provided.
            if (commands != null)
            {
                // Attempt to connect.
                IOperationResult<NetDbConnection> connectResult = await CreateAndOpenConnectionAsync(token).ConfigureAwait(false);
                if (connectResult.Success)
                {
                    NetDbConnection connection = connectResult.DataContent!;
                    bool failed = false;
                    foreach (NetDbCommand command in commands)
                    {
                        NetDbConnection? previousConnection = command.Connection;
                        try
                        {
                            command.Connection = connection;
                            int rowsAffected = await command.ExecuteNonQueryAsync(token).ConfigureAwait(false);
                            totalRowsAffected += rowsAffected;
                        }
                        catch (Exception ex)
                        {
                            failed = true;
                            result.AddException(ex);
                            result.Success = false;
                        }
                        finally
                        {
                            command.Connection = previousConnection;
                        }
                        if (failed)
                        {
                            break;
                        }
                    }

                    // Report success only when every command completed.
                    if (!failed)
                    {
                        result.Success = true;
                        result.DataContent = totalRowsAffected;
                    }

                    // Close the connection.
                    connection.Close();
                    connection.Dispose();
                }
                else
                {
                    result.Success = false;
                    result.AddExceptions(connectResult.Exceptions);
                }

                // Dispose.
                connectResult.Dispose();
            }

            return result;
        }

        #endregion

        #region SQL Adapter Object Methods
        /// <summary>
        /// Creates the adapter instance.
        /// </summary>
        /// <returns>
        /// The <see cref="NetDbDataAdapter"/> instance.
        /// </returns>
        public IOperationResult<NetDbDataAdapter> CreateAdapterInstance(NetDbCommand? command)
        {
            OperationResult<NetDbDataAdapter> result;
            if (command != null)
            {
                try
                {
                    NetDbDataAdapter adapter = new NetDbDataAdapter(command);
                    result = new OperationResult<NetDbDataAdapter>(adapter);
                }
                catch (Exception ex)
                {
                    result = new OperationResult<NetDbDataAdapter>(false);
                    result.AddException(ex);
                }
            }
            else
            {
                result = new OperationResult<NetDbDataAdapter>(false);
            }

            return result;
        }
        #endregion

        #region SQL Data Reader Object Methods
        /// <summary>
        /// Executes the supplied SQL Query and returns the resulting SQL data reader.
        /// </summary>
        /// <param name="command">
        /// The <see cref="NetDbCommand"/> to be executed.
        /// </param>
        /// <param name="cancellationToken"></param>
        /// <returns>
        /// A <see cref="IOperationResult{T}"/> containing the <see cref="NetDbDataReader"/>
        /// resulting from the query, or the <see cref="Exception"/> if the operation
        /// failed.
        /// </returns>
        public virtual async Task<IOperationResult<NetDbDataReader>> ExecuteDataReaderAsync(NetDbCommand? command, CancellationToken? cancellationToken)
        {
            OperationResult<NetDbDataReader> result;

            if (command != null)
            {
                try
                {
                    if (cancellationToken is null)
                    {
                        cancellationToken = CancellationToken.None;
                    }

                    NetDbDataReader reader = await command.ExecuteReaderAsync(CommandBehavior.Default, cancellationToken.Value).ConfigureAwait(false);
                    result = new OperationResult<NetDbDataReader>(reader);
                }
                catch (Exception ex)
                {
                    result = new OperationResult<NetDbDataReader>(ex);
                }
            }
            else
            {
                result = new OperationResult<NetDbDataReader>(false);
            }

            return result;
        }
        /// <summary>
        /// Asynchronously executes the supplied NetDB SQL script.
        /// </summary>
        /// <param name="sql">The SQL script to execute.</param>
        /// <param name="token"></param>
        /// <returns>
        /// An operation result containing the affected row count or the execution errors.
        /// </returns>
        public Task<IOperationResult<int>> ExecuteUserSqlAsync(string sql, CancellationToken token) => ExecuteSqlAsync(sql, token);

        /// <summary>
        /// Executes the supplied SQL Query and returns the resulting content in a data table.
        /// </summary>
        /// <param name="command">
        /// The <see cref="NetDbCommand"/> to be executed.
        /// </param>
        /// <returns>
        /// A <see cref="IOperationResult{T}"/> containing the <see cref="DataTable"/>
        /// resulting from the query, or the <see cref="Exception"/> if the operation
        /// failed.
        /// </returns>
        public IOperationResult<DataTable> FillDataTable(NetDbCommand? command)
        {
            OperationResult<DataTable> result;

            if (command != null)
            {
                IOperationResult<NetDbDataAdapter> adapterResult = CreateAdapterInstance(command);
                if (adapterResult.Success)
                {
                    NetDbDataAdapter adapter = adapterResult.DataContent!;
                    DataTable table = new DataTable();
                    try
                    {
                        adapter.Fill(table);
                        result = new OperationResult<DataTable>(table);
                    }
                    catch (Exception ex)
                    {
                        result = new OperationResult<DataTable>(ex);
                    }
                    adapter.Dispose();
                }
                else
                {
                    result = new OperationResult<DataTable>();
                    adapterResult.CopyTo(result);
                    adapterResult.Dispose();
                }
            }
            else
            {
                result = new OperationResult<DataTable>(false);
            }

            return result;
        }
        /// <summary>
        /// Executes the supplied SQL Query and returns the resulting content in a data table.
        /// </summary>
        /// <param name="sqlQuery">
        /// The text of the SQL to be executed to read data.
        /// </param>
        /// <param name="token"></param>
        /// <returns>
        /// A <see cref="IOperationResult{T}"/> containing the <see cref="DataTable"/>
        /// resulting from the query, or the <see cref="Exception"/> if the operation
        /// failed.
        /// </returns>
        public async Task<IOperationResult<DataTable>> FillDataTableAsync(string sqlQuery, CancellationToken token)
        {
            OperationResult<DataTable> result;

            IOperationResult<NetDbConnection> connectResult = await CreateAndOpenConnectionAsync(token).ConfigureAwait(false);
            if (connectResult.Success)
            {
                NetDbConnection? connection = connectResult.DataContent;
                NetDbCommand command = new NetDbCommand(sqlQuery, connection);

                IOperationResult<NetDbDataAdapter> adapterResult = CreateAdapterInstance(command);
                if (adapterResult.Success)
                {
                    NetDbDataAdapter adapter = adapterResult.DataContent!;
                    DataTable table = new DataTable();
                    try
                    {
                        adapter.Fill(table);
                        result = new OperationResult<DataTable>(table);
                    }
                    catch (Exception ex)
                    {
                        result = new OperationResult<DataTable>(ex);
                    }
                    adapter.Dispose();
                }
                else
                {
                    result = new OperationResult<DataTable>();
                    adapterResult.CopyTo(result);
                    adapterResult.Dispose();
                }
                command.Dispose();
                connection?.Close();
                connection?.Dispose();
            }
            else
            {
                result = new OperationResult<DataTable>(false);
            }

            connectResult.Dispose();
            return result;
        }
        #endregion

        #region SQL Query Execution Methods
        /// <summary>
        /// Executes the specified SQL command object.
        /// </summary>
        /// <param name="command">
        /// The <see cref="NetDbCommand"/> instance to be executed.
        /// </param>
        /// <returns>
        /// An <see cref="IOperationResult{T}"/> of <see cref="int"/> containing the result of the operation.
        /// If successful, the result returns the number of rows affected.
        /// </returns>
        public IOperationResult<int> ExecuteCommand(NetDbCommand command)
        {
            OperationResult<int> result;
            try
            {
                int rowsAffected = command.ExecuteNonQuery();
                result = new OperationResult<int>(rowsAffected);
            }
            catch (Exception ex)
            {
                result = new OperationResult<int>(ex);
            }
            return result;
        }
        /// <summary>
        /// Executes the provided SQL Command instance and returns the result of the operation.
        /// </summary>
        /// <param name="command">
        /// A <see cref="NetDbCommand"/> instance containing a non-SELECT SQL query to
        /// be executed.
        /// </param>
        /// <param name="cancellationToken">A token used to cancel the operation.</param>
        /// <returns>
        /// A <see cref="IOperationResult{T}"/> of <see cref="int"/> containing the number of rows affected if
        /// successful; otherwise, contains the error message.
        /// </returns>
        public async Task<IOperationResult<int>> ExecuteCommandAsync(NetDbCommand command, CancellationToken cancellationToken = default)
        {
            OperationResult<int> result;
            try
            {
                int rowsAffected = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                result = new OperationResult<int>(rowsAffected);
            }
            catch (Exception ex)
            {
                result = new OperationResult<int>(ex);
            }
            return result;
        }

        /// <summary>
        /// Attempts to execute the specified SQL command text with the supplied
        /// parameters.
        /// </summary>
        /// <param name="sqlText">
        /// A string containing the SQL to be executed.
        /// </param>
        /// <param name="parameterList">
        /// An <see cref="IEnumerable{T}"/> of <see cref="NetDbParameter"/> instances to send to the command.
        /// </param>
        /// <returns>
        /// An <see cref="IOperationResult"/> instance containing the result of the operation.
        /// </returns>
        public IOperationResult<int> ExecuteParameterizedSql(string? sqlText, IEnumerable<NetDbParameter>? parameterList)
        {
            OperationResult<int> result = new OperationResult<int>();

            if (!string.IsNullOrEmpty(sqlText))
            {
                // Connect to SQL Server.
                IOperationResult<NetDbConnection> connectResult = CreateAndOpenConnection();
                if (connectResult.Success)
                {
                    // Create the command object.
                    NetDbConnection connection = connectResult.DataContent!;
                    IOperationResult<NetDbCommand> commandResult = CreateCommandInstance(sqlText, connection);
                    if (commandResult.Success)
                    {
                        NetDbCommand command = commandResult.DataContent!;
                        command.CommandType = CommandType.Text;

                        // Add the parameters to the command, if present.
                        if (parameterList != null)
                        {
                            command.Parameters.AddRange(parameterList.ToArray());
                        }

                        // Execute.
                        try
                        {
                            int rowsAffected = command.ExecuteNonQuery();
                            result.DataContent = rowsAffected;
                            result.Success = true;
                        }
                        catch (Exception ex)
                        {
                            AddException(ex);
                            result.AddException(ex);
                            result.Success = false;
                        }
                        command.Dispose();
                    }
                    else
                    {
                        commandResult.CopyTo(result);
                    }

                    commandResult.Dispose();
                    TryClose(connection);
                    connection.Dispose();
                }
                else
                {
                    connectResult.CopyTo(result);
                }

                connectResult.Dispose();
            }
            return result;
        }
        /// <summary>
        /// Attempts to execute the specified SQL command text with the supplied
        /// parameters.
        /// </summary>
        /// <param name="sqlText">
        /// A string containing the SQL to be executed.
        /// </param>
        /// <param name="parameterList">
        /// An <see cref="IEnumerable{T}"/> of <see cref="NetDbParameter"/> instances to send to the command.
        /// </param>
        /// <param name="token"></param>
        /// <returns>
        /// An <see cref="IOperationResult"/> instance containing the result of the operation.
        /// </returns>
        public async Task<IOperationResult<int>> ExecuteParameterizedSqlAsync(string sqlText, IEnumerable<NetDbParameter>? parameterList, CancellationToken token)
        {
            OperationResult<int> result = new OperationResult<int>();

            if (!string.IsNullOrEmpty(sqlText))
            {
                // Connect to SQL Server.
                IOperationResult<NetDbConnection> connectResult = await CreateAndOpenConnectionAsync(token).ConfigureAwait(false);
                if (connectResult.Success)
                {
                    // Create the command object.
                    NetDbConnection connection = connectResult.DataContent!;
                    IOperationResult<NetDbCommand> commandResult = CreateCommandInstance(sqlText, connection);
                    if (commandResult.Success)
                    {
                        NetDbCommand command = commandResult.DataContent!;
                        command.CommandType = CommandType.Text;

                        // Add the parameters to the command, if present.
                        if (parameterList != null)
                        {
                            command.Parameters.AddRange(parameterList.ToArray());
                        }

                        // Execute.
                        try
                        {
                            int rowsAffected = await command.ExecuteNonQueryAsync(token).ConfigureAwait(false);
                            result.DataContent = rowsAffected;
                            result.Success = true;
                        }
                        catch (Exception ex)
                        {
                            AddException(ex);
                            result.AddException(ex);
                            result.Success = false;
                        }
                        command.Dispose();
                    }
                    else
                    {
                        commandResult.CopyTo(result);
                    }

                    commandResult.Dispose();
                    TryClose(connection);
                    connection.Dispose();
                }
                else
                {
                    connectResult.CopyTo(result);
                }

                connectResult.Dispose();
            }
            return result;
        }
        /// <summary>
        /// Attempts to execute the supplied SQL statement.
        /// </summary>
        /// <param name="sql">
        /// A string containing the SQL statement to be executed.
        /// </param>
        /// <returns>
        /// An <see cref="IOperationResult{T}"/> of <see cref="int"/> containing the result of the operation.
        /// If successful, the result contains an integer indicating the number of affected rows.
        /// </returns>
        public IOperationResult<int> ExecuteSql(string? sql)
        {
            OperationResult<int> result = new OperationResult<int>(false);

            if (!string.IsNullOrEmpty(sql))
            {
                // Connect to SQL Server.
                IOperationResult<NetDbConnection> connectResult = CreateAndOpenConnection();
                if (connectResult.Success)
                {
                    // Create the command instance.
                    NetDbConnection connection = connectResult.DataContent!;
                    IOperationResult<NetDbCommand> commandResult = CreateCommandInstance(sql, connection);
                    if (commandResult.Success)
                    {
                        NetDbCommand command = commandResult.DataContent!;
                        try
                        {
                            int rowsAffected = command.ExecuteNonQuery();
                            result.Success = true;
                            result.DataContent = rowsAffected;
                        }
                        catch (Exception ex)
                        {
                            AddException(ex);
                            result.AddException(ex);
                        }
                        command.Dispose();
                    }
                    else
                    {
                        commandResult.CopyTo(result);
                    }

                    commandResult.Dispose();
                    TryClose(connection);
                    connection.Dispose();
                }
                else
                {
                    connectResult.CopyTo(result);
                }
            }
            return result;

        }
        /// <summary>
        /// Attempts to execute the supplied SQL statement.
        /// </summary>
        /// <param name="sql">
        /// A string containing the SQL statement to be executed.
        /// </param>
        /// <param name="token"></param>
        /// <returns>
        /// An <see cref="IOperationResult{T}"/> of <see cref="int"/> containing the result of the operation.
        /// If successful, the result contains an integer indicating the number of affected rows.
        /// </returns>
        public async Task<IOperationResult<int>> ExecuteSqlAsync(string sql, CancellationToken token)
        {
            OperationResult<int> result = new OperationResult<int>(false);

            if (!string.IsNullOrEmpty(sql))
            {
                // Connect to SQL Server.
                IOperationResult<NetDbConnection> connectResult = await CreateAndOpenConnectionAsync(token).ConfigureAwait(false);
                if (connectResult.Success)
                {
                    // Create the command instance.
                    NetDbConnection connection = connectResult.DataContent!;
                    IOperationResult<NetDbCommand> commandResult = CreateCommandInstance(sql, connection);
                    if (commandResult.Success)
                    {
                        NetDbCommand command = commandResult.DataContent!;
                        try
                        {
                            int rowsAffected = await command.ExecuteNonQueryAsync(token).ConfigureAwait(false);
                            result.Success = true;
                            result.DataContent = rowsAffected;
                        }
                        catch (Exception ex)
                        {
                            AddException(ex);
                            result.AddException(ex);
                        }
                        command.Dispose();
                    }
                    else
                    {
                        commandResult.CopyTo(result);
                    }

                    commandResult.Dispose();
                    TryClose(connection);
                    connection.Dispose();
                }
                else
                {
                    connectResult.CopyTo(result);
                }
            }
            return result;
        }
        /// <summary>
        /// Attempts to execute the specified stored procedure with the specified
        /// parameters.
        /// </summary>
        /// <param name="storedProcedure">
        /// A string containing the name of the SQL stored procedure to be executed.
        /// </param>
        /// <param name="parameterList">
        /// An <see cref="IEnumerable{T}"/> of <see cref="NetDbParameter"/> instances to send to the command.
        /// </param>
        /// <returns>
        /// An <see cref="IOperationResult{T}"/> of <see cref="int"/> containing the result of the operation.
        /// If successful, the result contains an integer indicating the number of affected rows.
        /// </returns>
        public IOperationResult<int> ExecuteStoredProcedure(string storedProcedure, IEnumerable<NetDbParameter>? parameterList)
        {
            OperationResult<int> result = new OperationResult<int>(false);

            if (!string.IsNullOrEmpty(storedProcedure))
            {
                // Connect to SQL Server.
                IOperationResult<NetDbConnection> connectResult = CreateAndOpenConnection();
                if (connectResult.Success)
                {
                    // Create the command object.
                    NetDbConnection connection = connectResult.DataContent!;
                    IOperationResult<NetDbCommand> commandResult = CreateCommandInstance(storedProcedure, connection);
                    if (commandResult.Success)
                    {
                        NetDbCommand command = commandResult.DataContent!;
                        command.CommandType = CommandType.StoredProcedure;

                        // Add the parameters to the command, if present.
                        if (parameterList != null)
                        {
                            command.Parameters.AddRange(parameterList.ToArray());
                        }

                        // Execute.
                        try
                        {
                            int rows = command.ExecuteNonQuery();
                            result.DataContent = rows;
                            result.Success = true;
                        }
                        catch (Exception ex)
                        {
                            AddException(ex);
                            result.AddException(ex);
                            result.Success = false;
                        }
                        command.Dispose();
                    }
                    else
                    {
                        commandResult.CopyTo(result);
                    }

                    commandResult.Dispose();
                    TryClose(connection);
                    connection.Dispose();
                }
                else
                {
                    connectResult.CopyTo(result);
                }

                connectResult.Dispose();
            }
            return result;
        }
        /// <summary>
        /// Attempts to execute the specified stored procedure with the specified
        /// parameters.
        /// </summary>
        /// <param name="storedProcedure">
        /// A string containing the name of the SQL stored procedure to be executed.
        /// </param>
        /// <param name="parameterList">
        /// An <see cref="IEnumerable{T}"/> of <see cref="NetDbParameter"/> instances to send to the command.
        /// </param>
        /// <param name="token"></param>
        /// <returns>
        /// An <see cref="IOperationResult{T}"/> of <see cref="int"/> containing the result of the operation.
        /// If successful, the result contains an integer indicating the number of affected rows.
        /// </returns>
        public async Task<IOperationResult<int>> ExecuteStoredProcedureAsync(string storedProcedure, IEnumerable<NetDbParameter>? parameterList, CancellationToken token)
        {
            OperationResult<int> result = new OperationResult<int>(false);

            if (!string.IsNullOrEmpty(storedProcedure))
            {
                // Connect to SQL Server.
                IOperationResult<NetDbConnection> connectResult = await CreateAndOpenConnectionAsync(token).ConfigureAwait(false);
                if (connectResult.Success)
                {
                    // Create the command object.
                    NetDbConnection connection = connectResult.DataContent!;
                    IOperationResult<NetDbCommand> commandResult = CreateCommandInstance(storedProcedure, connection);
                    if (commandResult.Success)
                    {
                        NetDbCommand command = commandResult.DataContent!;
                        command.CommandType = CommandType.StoredProcedure;

                        // Add the parameters to the command, if present.
                        if (parameterList != null)
                        {
                            command.Parameters.AddRange(parameterList.ToArray());
                        }

                        // Execute.
                        try
                        {
                            int rows = await command.ExecuteNonQueryAsync(token).ConfigureAwait(false);
                            result.DataContent = rows;
                            result.Success = true;
                        }
                        catch (Exception ex)
                        {
                            AddException(ex);
                            result.AddException(ex);
                            result.Success = false;
                        }
                        command.Dispose();
                    }
                    else
                    {
                        commandResult.CopyTo(result);
                    }

                    commandResult.Dispose();
                    TryClose(connection);
                    connection.Dispose();
                }
                else
                {
                    connectResult.CopyTo(result);
                }

                connectResult.Dispose();
            }
            return result;
        }
        #endregion

        #region Data Reader Methods / Functions
        /// <summary>
        /// Executes the supplied SQL Query and returns the resulting SQL data reader.
        /// </summary>
        /// <param name="NetDbCommand">
        /// A string containing the SQL to be executed.
        /// </param>
        /// <returns>
        /// An <see cref="IOperationResult{T}"/> of <see cref="NetDbDataReader"/> containing the result of the operation.
        /// If successful, the result returns a the <see cref="NetDbDataReader"/> resulting from the query.
        /// </returns>
        public IOperationResult<NetDbDataReader> GetDataReader(string NetDbCommand)
        {
            OperationResult<NetDbDataReader> result = new OperationResult<NetDbDataReader>(false);

            //
            // Do not dispose of the command or connection objects as their ownership will be passed to the returned
            // reader instance - if successful; otherwise, both are disposed of in the exception handler.
            //

            // Connect to SQL Server.
            IOperationResult<NetDbConnection> connectResult = CreateAndOpenConnection();
            if (connectResult.Success)
            {
                // Create the command instance.
                NetDbConnection connection = connectResult.DataContent!;
                IOperationResult<NetDbCommand> commandResult = CreateCommandInstance(NetDbCommand, connection);
                if (commandResult.Success)
                {
                    NetDbCommand command = commandResult.DataContent!;
                    result = (OperationResult<NetDbDataReader>)GetDataReader(command);
                }
                commandResult.Dispose();
            }
            connectResult.Dispose();

            return result;
        }
        /// <summary>
        /// Executes the supplied SQL Query and returns the resulting SQL data reader.
        /// </summary>
        /// <param name="sqlCommand">
        /// A string containing the SQL to be executed.
        /// </param>
        /// <param name="token"></param>
        /// <returns>
        /// An <see cref="IOperationResult{T}"/> of <see cref="NetDbDataReader"/> containing the result of the operation.
        /// If successful, the result returns a the <see cref="NetDbDataReader"/> resulting from the query.
        /// </returns>
        public async Task<IOperationResult<NetDbDataReader>> GetDataReaderAsync(string sqlCommand, CancellationToken token)
        {
            OperationResult<NetDbDataReader> result = new OperationResult<NetDbDataReader>(false);

            //
            // Do not dispose of the command or connection objects as their ownership will be passed to the returned
            // reader instance - if successful; otherwise, both are disposed of in the exception handler.
            //

            // Connect to SQL Server.
            IOperationResult<NetDbConnection> connectResult = await CreateAndOpenConnectionAsync(token).ConfigureAwait(false);
            if (connectResult.Success)
            {
                // Create the command instance.
                NetDbConnection connection = connectResult.DataContent!;
                IOperationResult<NetDbCommand> commandResult = CreateCommandInstance(sqlCommand, connection);
                if (commandResult.Success)
                {
                    NetDbCommand command = commandResult.DataContent!;
                    result = (OperationResult<NetDbDataReader>)await GetDataReaderAsync(command, token).ConfigureAwait(false);
                }
                commandResult.Dispose();
            }
            connectResult.Dispose();

            return result;
        }
        /// <summary>
        /// Executes the supplied SQL Query and returns the resulting SQL data reader.
        /// </summary>
        /// <param name="command">
        /// The <see cref="NetDbCommand"/> to be executed.
        /// </param>
        /// <returns>
        /// An <see cref="IOperationResult{T}"/> of <see cref="NetDbDataReader"/> containing the result of the operation.
        /// If successful, the result returns a the <see cref="NetDbDataReader"/> resulting from the query.
        /// </returns>
        public IOperationResult<NetDbDataReader> GetDataReader(NetDbCommand command)
        {
            OperationResult<NetDbDataReader> result = new OperationResult<NetDbDataReader>(false);

            try
            {
                NetDbDataReader reader = command.ExecuteReader(CommandBehavior.SequentialAccess | CommandBehavior.SingleResult);
                result.Success = true;
                result.DataContent = reader;
            }
            catch (Exception ex)
            {
                AddException(ex);
                result.AddException(ex);
            }

            return result;
        }
        /// <summary>
        /// Executes the supplied SQL Query and returns the resulting SQL data reader.
        /// </summary>
        /// <param name="command">
        /// The <see cref="NetDbCommand"/> to be executed.
        /// </param>
        /// <param name="token">A token used to cancel the operation.</param>
        /// <returns>
        /// An <see cref="IOperationResult{T}"/> of <see cref="NetDbDataReader"/> containing the result of the operation.
        /// If successful, the result returns a the <see cref="NetDbDataReader"/> resulting from the query.
        /// </returns>
        public async Task<IOperationResult<NetDbDataReader>> GetDataReaderAsync(NetDbCommand command, CancellationToken token = default)
        {
            OperationResult<NetDbDataReader> result = new OperationResult<NetDbDataReader>(false);

            try
            {
                NetDbDataReader reader = await command.ExecuteReaderAsync(CommandBehavior.SequentialAccess, token)
                    .ConfigureAwait(false);
                result.Success = true;
                result.DataContent = reader;
            }
            catch (Exception ex)
            {
                AddException(ex);
                result.AddException(ex);
            }

            return result;
        }
        /// <summary>
        /// Attempts to execute the specified query and return an <see cref="NetDbDataReader"/>
        /// instance containing zero or one rows in the results.
        /// </summary>
        /// <param name="sqlToExecute">
        /// A string containing the SQL query to execute.
        /// </param>
        /// <returns>
        /// An <see cref="IOperationResult{T}"/> containing the result of the operation.
        /// If successful, the result contains an <see cref="NetDbDataReader"/> containing the results for reading.
        /// </returns>
        public IOperationResult<NetDbDataReader?> GetOneRowReaderForQuery(string sqlToExecute)
        {
            OperationResult<NetDbDataReader?> result = new OperationResult<NetDbDataReader?>(false);

            //
            // Do not dispose of the command or connection objects as their ownership will be passed to the returned
            // reader instance - if successful; otherwise, both are disposed of in the exception handler.
            //

            // Connect to SQL Server.
            IOperationResult<NetDbConnection> connectResult = CreateAndOpenConnection();
            if (connectResult.Success)
            {
                // Create the command instance.
                NetDbConnection connection = connectResult.DataContent!;
                IOperationResult<NetDbCommand> commandResult = CreateCommandInstance(sqlToExecute, connection);
                if (commandResult.Success)
                {
                    NetDbCommand command = commandResult.DataContent!;
                    try
                    {
                        NetDbDataReader reader = command.ExecuteReader(CommandBehavior.SequentialAccess | CommandBehavior.SingleResult);
                        result.DataContent = reader;
                        result.Success = true;
                    }
                    catch (Exception ex)
                    {
                        command.Dispose();
                        connection.Dispose();
                        AddException(ex);
                        result.AddException(ex);
                    }
                }
                else
                {
                    commandResult.CopyTo(result);
                }
            }
            else
            {
                connectResult.CopyTo(result);
            }

            connectResult.Dispose();

            return result;
        }
        /// <summary>
        /// Attempts to execute the specified query and return an <see cref="NetDbDataReader"/>
        /// instance containing zero or one rows in the results.
        /// </summary>
        /// <param name="sqlToExecute">
        /// A string containing the SQL query to execute.
        /// </param>
        /// <param name="token"></param>
        /// <returns>
        /// An <see cref="IOperationResult{T}"/> containing the result of the operation.
        /// If successful, the result contains an <see cref="NetDbDataReader"/> containing the results for reading.
        /// </returns>
        public async Task<IOperationResult<NetDbDataReader?>> GetOneRowReaderForQueryAsync(string sqlToExecute, CancellationToken token)
        {
            OperationResult<NetDbDataReader?> result = new OperationResult<NetDbDataReader?>(false);

            //
            // Do not dispose of the command or connection objects as their ownership will be passed to the returned
            // reader instance - if successful; otherwise, both are disposed of in the exception handler.
            //

            // Connect to SQL Server.
            IOperationResult<NetDbConnection> connectResult = await CreateAndOpenConnectionAsync(token).ConfigureAwait(false);
            if (connectResult.Success)
            {
                // Create the command instance.
                NetDbConnection connection = connectResult.DataContent!;
                IOperationResult<NetDbCommand> commandResult = CreateCommandInstance(sqlToExecute, connection);
                if (commandResult.Success)
                {
                    NetDbCommand command = commandResult.DataContent!;
                    try
                    {
                        NetDbDataReader reader = await command.ExecuteReaderAsync(
                            CommandBehavior.SequentialAccess | CommandBehavior.SingleResult, token)
                            .ConfigureAwait(false);

                        result.DataContent = reader;
                        result.Success = true;
                    }
                    catch (Exception ex)
                    {
                        command.Dispose();
                        connection.Dispose();
                        AddException(ex);
                        result.AddException(ex);
                    }
                }
                else
                {
                    commandResult.CopyTo(result);
                }
            }
            else
            {
                connectResult.CopyTo(result);
            }

            connectResult.Dispose();

            return result;
        }
        /// <summary>
        /// Attempts to execute the specified query and return an <see cref="NetDbDataReader"/>
        /// instance containing zero or one rows in the results.
        /// </summary>
        /// <param name="command">
        /// The <see cref="NetDbCommand"/> to execute to retrieve the data.
        /// </param>
        /// <returns>
        /// An <see cref="IOperationResult{T}"/> containing the result of the operation.
        /// If successful, the result contains an <see cref="NetDbDataReader"/> containing the results for reading.
        /// </returns>
        public IOperationResult<NetDbDataReader?> GetOneRowReaderForQuery(NetDbCommand command)
        {
            OperationResult<NetDbDataReader?> result = new OperationResult<NetDbDataReader?>(false);

            try
            {
                NetDbDataReader reader = command.ExecuteReader(CommandBehavior.SingleResult | CommandBehavior.SingleRow);
                result.DataContent = reader;
                result.Success = true;
            }
            catch (Exception ex)
            {
                AddException(ex);
                result.AddException(ex);
            }

            return result;
        }
        /// <summary>
        /// Attempts to execute the specified query and return an <see cref="NetDbDataReader"/>
        /// instance containing zero or one rows in the results.
        /// </summary>
        /// <param name="command">
        /// The <see cref="NetDbCommand"/> to execute to retrieve the data.
        /// </param>
        /// <param name="token">A token used to cancel the operation.</param>
        /// <returns>
        /// An <see cref="IOperationResult{T}"/> containing the result of the operation.
        /// If successful, the result contains an <see cref="NetDbDataReader"/> containing the results for reading.
        /// </returns>
        public async Task<IOperationResult<NetDbDataReader?>> GetOneRowReaderForQueryAsync(NetDbCommand command, CancellationToken token = default)
        {
            OperationResult<NetDbDataReader?> result = new OperationResult<NetDbDataReader?>(false);

            try
            {
                NetDbDataReader reader = await command.ExecuteReaderAsync(
                    CommandBehavior.SingleResult | CommandBehavior.SingleRow, token)
                    .ConfigureAwait(false);
                result.DataContent = reader;
                result.Success = true;
            }
            catch (Exception ex)
            {
                AddException(ex);
                result.AddException(ex);
            }

            return result;
        }
        /// <summary>
        /// Attempts to execute the specified query and return an <see cref="NetDbDataReader"/>
        /// instance containing the results.
        /// </summary>
        /// <param name="sqlToExecute">
        /// A string containing the SQL query to execute.
        /// </param>
        /// <returns>
        /// An <see cref="IOperationResult{T}"/> containing the result of the operation.
        /// If successful, the result contains an <see cref="NetDbDataReader"/> containing the results for reading.
        /// </returns>
        public IOperationResult<NetDbDataReader?> GetReaderForMultiResultQuery(string sqlToExecute)
        {
            OperationResult<NetDbDataReader?> result = new OperationResult<NetDbDataReader?>(false);

            //
            // Do not dispose of the command or connection objects as their ownership will be passed to the returned
            // reader instance - if successful; otherwise, both are disposed of in the exception handler.
            //

            // Connect to SQL Server.
            IOperationResult<NetDbConnection> connectResult = CreateAndOpenConnection();
            if (connectResult.Success)
            {
                // Create the command instance.
                NetDbConnection connection = connectResult.DataContent!;
                IOperationResult<NetDbCommand> commandResult = CreateCommandInstance(sqlToExecute, connection);
                if (commandResult.Success)
                {
                    NetDbCommand? command = commandResult.DataContent;
                    if (command != null)
                    {
                        IOperationResult<NetDbDataReader?> execResult = GetReaderForMultiResultQuery(command);
                        execResult.CopyTo(result);
                        execResult.Dispose();
                    }
                }
                else
                {
                    commandResult.CopyTo(result);
                }

                commandResult.Dispose();
            }
            else
            {
                connectResult.CopyTo(result);
            }

            connectResult.Dispose();
            return result;
        }
        /// <summary>
        /// Attempts to execute the specified query and return an <see cref="NetDbDataReader"/>
        /// instance containing the results.
        /// </summary>
        /// <param name="command">
        /// The <see cref="NetDbCommand"/> to execute to retrieve the data.
        /// </param>
        /// <returns>
        /// An <see cref="IOperationResult{T}"/> containing the result of the operation.
        /// If successful, the result contains an <see cref="NetDbDataReader"/> containing the results for reading.
        /// </returns>
        public IOperationResult<NetDbDataReader?> GetReaderForMultiResultQuery(NetDbCommand command)
        {
            OperationResult<NetDbDataReader?> result = new OperationResult<NetDbDataReader?>(false);

            //
            // Do not dispose of the command or connection objects as their ownership will be passed to the returned
            // reader instance - if successful; otherwise, both are disposed of in the exception handler.
            //
            try
            {
                NetDbDataReader reader = command.ExecuteReader();
                result.DataContent = reader;
                result.Success = true;
            }
            catch (Exception ex)
            {
                AddException(ex);
                result.AddException(ex);
                result.Success = false;
                command.Connection?.Close();
                command.Connection?.Dispose();
                command.Dispose();
            }

            return result;
        }
        /// <summary>
        /// Attempts to execute the specified query and return an <see cref="NetDbDataReader"/>
        /// instance containing the results.
        /// </summary>
        /// <param name="sqlToExecute">
        /// A string containing the SQL query to execute.
        /// </param>
        /// <param name="token"></param>
        /// <returns>
        /// An <see cref="IOperationResult{T}"/> containing the result of the operation.
        /// If successful, the result contains an <see cref="NetDbDataReader"/> containing the results for reading.
        /// </returns>
        public async Task<IOperationResult<NetDbDataReader?>> GetReaderForMultiResultQueryAsync(string sqlToExecute, CancellationToken token)
        {
            OperationResult<NetDbDataReader?> result = new OperationResult<NetDbDataReader?>(false);

            //
            // Do not dispose of the command or connection objects as their ownership will be passed to the returned
            // reader instance - if successful; otherwise, both are disposed of in the exception handler.
            //

            // Connect to SQL Server.
            IOperationResult<NetDbConnection> connectResult = await CreateAndOpenConnectionAsync(token).ConfigureAwait(false);
            if (connectResult.Success)
            {
                // Create the command instance.
                NetDbConnection connection = connectResult.DataContent!;
                IOperationResult<NetDbCommand> commandResult = CreateCommandInstance(sqlToExecute, connection);
                if (commandResult.Success)
                {
                    NetDbCommand? command = commandResult.DataContent;
                    result = (OperationResult<NetDbDataReader?>)await GetReaderForMultiResultQueryAsync(command, token).ConfigureAwait(false);
                }
                else
                {
                    commandResult.CopyTo(result);
                }

                commandResult.Dispose();
            }
            else
            {
                connectResult.CopyTo(result);
            }

            connectResult.Dispose();
            return result;
        }
        /// <summary>
        /// Attempts to execute the specified query and return an <see cref="NetDbDataReader"/>
        /// instance containing the results.
        /// </summary>
        /// <param name="command">
        /// The <see cref="NetDbCommand"/> to execute to retrieve the data.
        /// </param>
        /// <param name="token">A token used to cancel the operation.</param>
        /// <returns>
        /// An <see cref="IOperationResult{T}"/> containing the result of the operation.
        /// If successful, the result contains an <see cref="NetDbDataReader"/> containing the results for reading.
        /// </returns>
        public async Task<IOperationResult<NetDbDataReader?>> GetReaderForMultiResultQueryAsync(NetDbCommand? command, CancellationToken token = default)
        {
            OperationResult<NetDbDataReader?> result = new OperationResult<NetDbDataReader?>(false);

            if (command != null)
            {
                //
                // Do not dispose of the command or connection objects as their ownership will be passed to the returned
                // reader instance - if successful; otherwise, both are disposed of in the exception handler.
                //
                try
                {
                    NetDbDataReader reader = await command.ExecuteReaderAsync(CommandBehavior.Default, token).ConfigureAwait(false);
                    result.DataContent = reader;
                    result.Success = true;
                }
                catch (Exception ex)
                {
                    AddException(ex);
                    result.AddException(ex);
                    result.Success = false;
                    command.Connection?.Close();
                    command.Connection?.Dispose();
                    command.Dispose();
                }
            }
            return result;
        }
        /// <summary>
        /// Attempts to execute the specified SQL command and return an <see cref="NetDbDataReader"/>
        /// instance containing the results.
        /// </summary>
        /// <param name="command">
        /// A <see cref="NetDbCommand"/> instance containing the command definition.
        /// </param>
        /// <param name="sqlParamsList">
        /// A <see cref="List{T}"/> of <see cref="NetDbParameter"/> instances defined
        /// and populated for the stored procedure.
        /// </param>
        /// <returns>
        /// An <see cref="IOperationResult{T}"/> containing the result of the operation.
        /// If successful, the result contains an <see cref="NetDbDataReader"/> containing the results for reading.
        /// </returns>
        public IOperationResult<NetDbDataReader?> GetReaderForParameterizedCommand(NetDbCommand command,
            IEnumerable<NetDbParameter>? sqlParamsList)
        {
            OperationResult<NetDbDataReader?> result = new OperationResult<NetDbDataReader?>(false);

            IOperationResult<NetDbConnection> connectResult = CreateAndOpenConnection();
            if (connectResult.Success)
            {
                NetDbConnection connection = connectResult.DataContent!;

                // Configure the command.
                command.Connection = connection;
                command.CommandType = CommandType.Text;
                command.CommandTimeout = int.MaxValue;

                // Add the parameters.
                if (sqlParamsList != null)
                {
                    NetDbParameter[] list = sqlParamsList.ToArray();
                    if (list.Length > 0)
                    {
                        command.Parameters.AddRange(list);
                    }
                }

                try
                {
                    NetDbDataReader reader = command.ExecuteReader(CommandBehavior.SingleResult | CommandBehavior.SequentialAccess);
                    result.DataContent = reader;
                    result.Success = true;
                }
                catch (Exception ex)
                {
                    AddException(ex);
                    result.Success = false;
                    result.AddException(ex);
                    connection.Dispose();
                }
            }
            else
            {
                connectResult.CopyTo(result);
            }

            connectResult.Dispose();

            return result;
        }
        /// <summary>
        /// Attempts to execute the specified SQL command and return an <see cref="NetDbDataReader"/>
        /// instance containing the results.
        /// </summary>
        /// <param name="command">
        /// A <see cref="NetDbCommand"/> instance containing the command definition.
        /// </param>
        /// <param name="sqlParamsList">
        /// A <see cref="List{T}"/> of <see cref="NetDbParameter"/> instances defined
        /// and populated for the stored procedure.
        /// </param>
        /// <param name="token"></param>
        /// <returns>
        /// An <see cref="IOperationResult{T}"/> containing the result of the operation.
        /// If successful, the result contains an <see cref="NetDbDataReader"/> containing the results for reading.
        /// </returns>
        public async Task<IOperationResult<NetDbDataReader?>> GetReaderForParameterizedCommandAsync(NetDbCommand? command, IEnumerable<NetDbParameter>? sqlParamsList, CancellationToken token)
        {
            OperationResult<NetDbDataReader?> result = new OperationResult<NetDbDataReader?>(false);

            if (command != null)
            {
                IOperationResult<NetDbConnection> connectResult = await CreateAndOpenConnectionAsync(token).ConfigureAwait(false);
                if (connectResult.Success)
                {
                    NetDbConnection connection = connectResult.DataContent!;

                    // Configure the command.
                    command.Connection = connection;
                    command.CommandType = CommandType.Text;
                    command.CommandTimeout = int.MaxValue;

                    // Add the parameters.
                    if (sqlParamsList != null)
                    {
                        NetDbParameter[] list = sqlParamsList.ToArray();
                        if (list.Length > 0)
                        {
                            command.Parameters.AddRange(list);
                        }
                    }

                    try
                    {
                        NetDbDataReader reader = await command.ExecuteReaderAsync(
                            CommandBehavior.SingleResult | CommandBehavior.SequentialAccess, token)
                            .ConfigureAwait(false);
                        result.DataContent = reader;
                        result.Success = true;
                    }
                    catch (Exception ex)
                    {
                        AddException(ex);
                        result.Success = false;
                        result.AddException(ex);
                        connection.Dispose();
                    }
                }
                else
                {
                    connectResult.CopyTo(result);
                }

                connectResult.Dispose();
            }
            return result;
        }
        /// <summary>
        /// Attempts to execute the specified SQL command as a stored procedure and return an <see cref="NetDbDataReader"/>
        /// instance containing the results.
        /// </summary>
        /// <param name="storedProcedure">
        /// A <see cref="NetDbCommand"/> instance containing the name of the stored procedure to execute.
        /// </param>
        /// <param name="sqlParamsList">
        /// A <see cref="List{T}"/> of <see cref="NetDbParameter"/> instances defined
        /// and populated for the stored procedure.
        /// </param>
        /// <returns>
        /// An <see cref="IOperationResult{T}"/> containing the result of the operation.
        /// If successful, the result contains an <see cref="NetDbDataReader"/> containing the results for reading.
        /// </returns>
        public IOperationResult<NetDbDataReader?> GetReaderForStoredProcedure(NetDbCommand storedProcedure, IEnumerable<NetDbParameter> sqlParamsList)
        {
            OperationResult<NetDbDataReader?> result = new OperationResult<NetDbDataReader?>(false);

            IOperationResult<NetDbConnection> connectResult = CreateAndOpenConnection();
            if (connectResult.Success)
            {
                NetDbConnection connection = connectResult.DataContent!;

                // Configure the command.
                storedProcedure.Connection = connection;
                storedProcedure.CommandType = CommandType.StoredProcedure;
                storedProcedure.CommandTimeout = int.MaxValue;

                // Add the parameters.
                NetDbParameter[] list = sqlParamsList.ToArray();
                if (list.Length > 0)
                {
                    storedProcedure.Parameters.AddRange(list);
                }

                try
                {
                    NetDbDataReader reader = storedProcedure.ExecuteReader(CommandBehavior.SingleResult | CommandBehavior.SequentialAccess);
                    result.DataContent = reader;
                    result.Success = true;
                }
                catch (Exception ex)
                {
                    AddException(ex);
                    result.Success = false;
                    result.AddException(ex);
                    connection.Dispose();
                }
            }
            else
            {
                connectResult.CopyTo(result);
            }

            connectResult.Dispose();

            return result;
        }
        /// <summary>
        /// Attempts to execute the specified SQL command as a stored procedure and return an <see cref="NetDbDataReader"/>
        /// instance containing the results.
        /// </summary>
        /// <param name="storedProcedure">
        /// A <see cref="NetDbCommand"/> instance containing the name of the stored procedure to execute.
        /// </param>
        /// <param name="sqlParamsList">
        /// A <see cref="List{T}"/> of <see cref="NetDbParameter"/> instances defined
        /// and populated for the stored procedure.
        /// </param>
        /// <param name="token"></param>
        /// <returns>
        /// An <see cref="IOperationResult{T}"/> containing the result of the operation.
        /// If successful, the result contains an <see cref="NetDbDataReader"/> containing the results for reading.
        /// </returns>
        public async Task<IOperationResult<NetDbDataReader?>> GetReaderForStoredProcedureAsync(NetDbCommand storedProcedure, IEnumerable<NetDbParameter>? sqlParamsList, CancellationToken token)
        {
            OperationResult<NetDbDataReader?> result = new OperationResult<NetDbDataReader?>(false);

            IOperationResult<NetDbConnection> connectResult = await CreateAndOpenConnectionAsync(token).ConfigureAwait(false);
            if (connectResult.Success)
            {
                NetDbConnection connection = connectResult.DataContent!;

                // Configure the command.
                storedProcedure.Connection = connection;
                storedProcedure.CommandType = CommandType.StoredProcedure;
                storedProcedure.CommandTimeout = int.MaxValue;

                // Add the parameters.
                if (sqlParamsList != null)
                {
                    NetDbParameter[] list = sqlParamsList.ToArray();
                    if (list.Length > 0)
                    {
                        storedProcedure.Parameters.AddRange(list);
                    }
                }

                try
                {
                    NetDbDataReader reader = await storedProcedure.ExecuteReaderAsync(
                        CommandBehavior.SingleResult | CommandBehavior.SequentialAccess, token)
                        .ConfigureAwait(false);
                    result.DataContent = reader;
                    result.Success = true;
                }
                catch (Exception ex)
                {
                    AddException(ex);
                    result.Success = false;
                    result.AddException(ex);
                    connection.Dispose();
                }
            }
            else
            {
                connectResult.CopyTo(result);
            }

            connectResult.Dispose();

            return result;
        }


        /// <summary>
        /// Attempts to execute the specified stored procedure and return an <see cref="NetDbDataReader"/>
        /// instance containing the results.
        /// </summary>
        /// <param name="command">
        /// A <see cref="NetDbCommand"/> instance containing the command definition.
        /// </param>
        /// <param name="sqlParamsList">
        /// A <see cref="List{T}"/> of <see cref="NetDbParameter"/> instances defined
        /// and populated for the stored procedure.
        /// </param>
        /// <returns>
        /// An <see cref="IOperationResult{T}"/> containing the result of the operation.
        /// If successful, the result contains an <see cref="NetDbDataReader"/> containing the results for reading.
        /// </returns>
        public IOperationResult<NetDbDataReader?> GetMultiResultSetReaderForParameterizedCommand(NetDbCommand command, IEnumerable<NetDbParameter> sqlParamsList)
        {
            OperationResult<NetDbDataReader?> result = new OperationResult<NetDbDataReader?>(false);

            IOperationResult<NetDbConnection> connectResult = CreateAndOpenConnection();
            if (connectResult.Success)
            {
                NetDbConnection connection = connectResult.DataContent!;

                // Configure the command.
                command.Connection = connection;
                command.CommandType = CommandType.Text;
                command.CommandTimeout = int.MaxValue;

                // Add the parameters.
                NetDbParameter[] list = sqlParamsList.ToArray();
                if (list.Length > 0)
                {
                    command.Parameters.AddRange(list);
                }

                try
                {
                    NetDbDataReader reader = command.ExecuteReader(CommandBehavior.SequentialAccess);
                    result.DataContent = reader;
                    result.Success = true;
                }
                catch (Exception ex)
                {
                    AddException(ex);
                    result.Success = false;
                    result.AddException(ex);
                    connection.Dispose();
                }
            }
            else
            {
                connectResult.CopyTo(result);
            }

            connectResult.Dispose();

            return result;
        }
        /// <summary>
        /// Attempts to execute the specified stored procedure and return an <see cref="NetDbDataReader"/>
        /// instance containing the results.
        /// </summary>
        /// <param name="command">
        /// A <see cref="NetDbCommand"/> instance containing the command definition.
        /// </param>
        /// <param name="sqlParamsList">
        /// A <see cref="List{T}"/> of <see cref="NetDbParameter"/> instances defined
        /// and populated for the stored procedure.
        /// </param>
        /// <param name="token"></param>
        /// <returns>
        /// An <see cref="IOperationResult{T}"/> containing the result of the operation.
        /// If successful, the result contains an <see cref="NetDbDataReader"/> containing the results for reading.
        /// </returns>
        public async Task<IOperationResult<NetDbDataReader?>> GetMultiResultSetReaderForParameterizedCommandAsync(NetDbCommand command, IEnumerable<NetDbParameter> sqlParamsList, CancellationToken token)
        {
            OperationResult<NetDbDataReader?> result = new OperationResult<NetDbDataReader?>(false);

            IOperationResult<NetDbConnection> connectResult = await CreateAndOpenConnectionAsync(token).ConfigureAwait(false);
            if (connectResult.Success)
            {
                NetDbConnection connection = connectResult.DataContent!;

                // Configure the command.
                command.Connection = connection;
                command.CommandType = CommandType.Text;
                command.CommandTimeout = int.MaxValue;

                // Add the parameters.
                NetDbParameter[] list = sqlParamsList.ToArray();
                if (list.Length > 0)
                {
                    command.Parameters.AddRange(list);
                }

                try
                {
                    NetDbDataReader reader = await command.ExecuteReaderAsync(CommandBehavior.SequentialAccess, token)
                        .ConfigureAwait(false);
                    result.DataContent = reader;
                    result.Success = true;
                }
                catch (Exception ex)
                {
                    AddException(ex);
                    result.Success = false;
                    result.AddException(ex);
                    connection.Dispose();
                }
            }
            else
            {
                connectResult.CopyTo(result);
            }

            connectResult.Dispose();

            return result;
        }
        #endregion

        #region General Utility Methods
        /// <summary>
        /// Gets the name of the database exposed by the current NetDB connection.
        /// </summary>
        /// <returns>
        /// An operation result containing the single database name, <c>main</c>, when the connection succeeds.
        /// </returns>
        public IOperationResult<List<string>> GetDatabaseNames()
        {
            OperationResult<List<string>> result = new OperationResult<List<string>>(false);

            IOperationResult<NetDbConnection> connectResult = CreateAndOpenConnection();
            if (connectResult.Success && connectResult.DataContent is { } connection)
            {
                result.Success = true;
                result.DataContent = [connection.Database];
                connection.Dispose();
            }
            else
            {
                connectResult.CopyTo(result);
            }
            connectResult.Dispose();

            return result;
        }
        /// <summary>
        /// Asynchronously gets the name of the database exposed by the current NetDB connection.
        /// </summary>
        /// <returns>
        /// An operation result containing the single database name, <c>main</c>, when the connection succeeds.
        /// </returns>
        public async Task<IOperationResult<List<string>>> GetDatabaseNamesAsync(CancellationToken token)
        {
            OperationResult<List<string>> result = new OperationResult<List<string>>(false);

            IOperationResult<NetDbConnection> connectResult = await CreateAndOpenConnectionAsync(token).ConfigureAwait(false);
            if (connectResult.Success && connectResult.DataContent is { } connection)
            {
                result.Success = true;
                result.DataContent = [connection.Database];
                await connection.DisposeAsync().ConfigureAwait(false);
            }
            else
            {
                connectResult.CopyTo(result);
            }
            connectResult.Dispose();

            return result;
        }
        /// <summary>
        /// Validates a NetDB SQL script and wraps it in a command.
        /// </summary>
        /// <param name="sqlQuery">The SQL script, or null.</param>
        /// <returns>
        /// A list containing one NetDB command for the script, or null when the input is null.
        /// Keeping the script in one command preserves NetDB's all-or-nothing script behavior.
        /// </returns>
        /// <exception cref="FormatException">The script is malformed or unsupported by NetDB.</exception>
        public static List<NetDbCommand>? GetStatements(string? sqlQuery)
        {
            if (sqlQuery is null)
            {
                return null;
            }

            NetDbCommand command = new NetDbCommand(sqlQuery);
            command.Prepare();
            return [command];
        }
        /// <summary>
        /// Determines whether the specified SQL query has a select statement.
        /// </summary>
        /// <param name="sql">
        /// A string containing the SQL statement to examine.</param>
        /// <returns>
        ///   <c>true</c> if the specified SQL has select; otherwise, <c>false</c>.
        /// </returns>
        public static bool HasSelect(string? sql)
        {
            return sql is not null && ScriptParser.Parse(sql).Any(statement => statement is SelectStatement);
        }
        /// <summary>
        /// Parses the supplied NetDB SQL script and returns a syntax error, if any.
        /// </summary>
        /// <param name="sql">The SQL script, or null.</param>
        /// <returns>
        /// A <see cref="FormatException"/> when parsing fails; otherwise, null.
        /// </returns>
        public static FormatException? ParseSqlString(string? sql)
        {
            if (sql is null)
            {
                return null;
            }

            try
            {
                ScriptParser.Parse(sql);
                return null;
            }
            catch (FormatException exception)
            {
                return exception;
            }
        }
        /// <summary>
        /// Asynchronously parses the supplied NetDB SQL script and returns a syntax error, if any.
        /// </summary>
        /// <param name="sql">The SQL script, or null.</param>
        /// <param name="token">A token used to cancel the operation.</param>
        /// <returns>A task producing the parse error, or null when parsing succeeds or the input is null.</returns>
        public async Task<FormatException?> ParseSqlAsync(string? sql, CancellationToken token = default)
        {
            token.ThrowIfCancellationRequested();
            if (sql is null)
            {
                return null;
            }

            try
            {
                await ScriptParser.ParseAsync(sql, token).ConfigureAwait(false);
                return null;
            }
            catch (FormatException exception)
            {
                return exception;
            }
        }

        /// <summary>
        /// Sets the name of the current database to be read from.
        /// </summary>
        /// <param name="databaseName">
        /// A string containing the name of the database.
        /// </param>
        public void SetDatabase(string databaseName)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(databaseName);

            if (!databaseName.Equals("main", StringComparison.OrdinalIgnoreCase))
            {
                throw new NotSupportedException("A NetDB connection exposes only the main database.");
            }
        }
        /// <summary>
        /// Tests the ability to connect to NetDB.
        /// </summary>
        /// <returns>
        /// An operation result indicating whether the connection succeeded.
        /// </returns>
        public IOperationResult TestConnection()
        {
            IOperationResult result = new OperationResult(false);

            IOperationResult<NetDbConnection> connectResult = CreateAndOpenConnection();
            if (connectResult.Success)
            {
                result.Success = true;
                connectResult.DataContent!.Dispose();
            }
            else
            {
                connectResult.CopyTo(result);
            }

            connectResult.Dispose();
            return result;
        }
        /// <summary>
        /// Asynchronously tests the ability to connect to NetDB.
        /// </summary>
        /// <returns>A task producing an operation result indicating whether the connection succeeded.</returns>
        public async Task<IOperationResult> TestConnectionAsync(CancellationToken token)
        {
            IOperationResult result = new OperationResult(false);

            IOperationResult<NetDbConnection> connectResult = await CreateAndOpenConnectionAsync(token).ConfigureAwait(false);
            if (connectResult.Success)
            {
                result.Success = true;
                connectResult.DataContent!.Dispose();
            }
            else
            {
                connectResult.CopyTo(result);
            }

            connectResult.Dispose();
            return result;
        }
        /// <summary>
        /// Tests the ability to connect to the database described by a NetDB connection string.
        /// </summary>
        /// <param name="connectionString">The NetDB connection string.</param>
        /// <returns>An operation result indicating whether the connection succeeded.</returns>
        public IOperationResult TestConnection(NetDbConnectionStringBuilder connectionString)
        {
            ArgumentNullException.ThrowIfNull(connectionString);
            _connectionString = new NetDbConnectionStringBuilder(connectionString.ToString());
            return TestConnection();
        }
        /// <summary>
        /// Asynchronously tests the ability to connect to the database described by a NetDB connection string.
        /// </summary>
        /// <param name="connectionString">The NetDB connection string.</param>
        /// <param name="token"></param>
        /// <returns>A task producing an operation result indicating whether the connection succeeded.</returns>
        public Task<IOperationResult> TestConnectionAsync(NetDbConnectionStringBuilder connectionString, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(connectionString);
            _connectionString = new NetDbConnectionStringBuilder(connectionString.ToString());
            return TestConnectionAsync(token);
        }
        #endregion

        #endregion

        #region Private Methods / Functions
        /// <summary>
        /// Creates an empty SQL command instance for the provided SQL connection.
        /// </summary>
        /// <param name="connection">
        /// The <see cref="NetDbConnection"/> instance to use.
        /// </param>
        /// <param name="result">
        /// The parent <see cref="IOperationResult"/> instance being used by the caller.
        /// </param>
        /// <returns>
        /// A <see cref="NetDbCommand"/> instance if successful; otherwise, returns <b>null</b>.
        /// </returns>
        private NetDbCommand? CreateEmptyNetDbCommandInstance(NetDbConnection connection, IOperationResult result)
        {
            NetDbCommand? command;
            try
            {
                command = new NetDbCommand(string.Empty, connection);
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.AddException(ex);
                command = null;
            }

            return command;
        }
        /// <summary>
        /// Closes the SQL Server connection.
        /// </summary>
        /// <param name="connection">The <see cref="NetDbConnection"/> instance to be closed.
        /// </param>
        private void TryClose(NetDbConnection? connection)
        {
            if (connection != null)
            {
                try
                {
                    connection.Close();
                }
                catch (Exception ex)
                {
                    AddException(ex);
                }
            }
        }
        #endregion
    }
}

