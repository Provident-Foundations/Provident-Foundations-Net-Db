using Provident.Foundations.Abstractions;
using Provident.Foundations.Constants;

namespace Provident.Foundations.NetDb.Data;

/// <summary>
/// Provides the base definition for direct NetDB data access implementations.
/// </summary>
/// <remarks>
/// This class provides the definition for implementing a general data-access class
/// used to query a NetDB Database.
/// </remarks>
/// <seealso cref="DataAccessBase"/>
public abstract class NetDbDataAccessBase : DataAccessBase
{
    #region Private Member Declarations
    /// <summary>
    /// The NetDB data provider instance.
    /// </summary>
    private NetDbDataProvider _provider;

    /// <summary>
    /// The provider supplied externally flag.
    /// </summary>
    private bool _providerExternal;

    /// <summary>
    /// The connection string.
    /// </summary>
    private readonly string _connectionString;
    #endregion

    #region Constructor / Dispose Methods
    /// <summary>
    /// Initializes a new instance of the <see cref="NetDbDataAccessBase"/> class.
    /// </summary>
    /// <param name="connectionString">
    /// A string containing the connection string to use to connect to a NetDB database.
    /// </param>
    protected NetDbDataAccessBase(string connectionString)
    {
        _connectionString = connectionString;
        _provider = NetDbProviderFactory.Instance.CreateDataProvider(connectionString);
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NetDbDataAccessBase"/> class.
    /// </summary>
    /// <param name="builder">
    /// A <see cref="NetDbConnectionStringBuilder"/> instance used to build the 
    /// connection string to use to connect to a NetDB database.
    /// </param>
    protected NetDbDataAccessBase(NetDbConnectionStringBuilder builder)
    {
        _connectionString = builder.ToString();
        _provider = NetDbProviderFactory.Instance.CreateDataProvider(_connectionString);
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NetDbDataAccessBase"/> class.
    /// </summary>
    /// <param name="providerReference">
    /// A reference to the <see cref="NetDbDataProvider"/> instance to use instead of locally creating one.
    /// </param>
    protected NetDbDataAccessBase(NetDbDataProvider providerReference)
    {
        _connectionString = providerReference.ConnectionString ?? string.Empty;
        _provider = providerReference;
        _providerExternal = true;
    }

    /// <summary>
    /// Releases unmanaged and - optionally - managed resources.
    /// </summary>
    /// <param name="disposing">
    /// <b>true</b> to release both managed and unmanaged resources;
    /// <b>false</b> to release only unmanaged resources.
    /// </param>
    protected override void Dispose(bool disposing)
    {
        if (!_providerExternal)
        {
            _provider?.Dispose();
        }

        _provider = null;
        _providerExternal = false;
        base.Dispose(disposing);
    }
    #endregion

    #region Protected Properties        
    /// <summary>
    /// Gets the connection string.
    /// </summary>
    /// <value>
    /// A string containing the connection information for a NetDB database.
    /// </value>
    protected string ConnectionString
    {
        get => _connectionString;
    }
    #endregion

    #region Internal Properties
    /// <summary>
    /// Gets the reference to the a NetDB database data provider instance used
    /// to perform queries against a NetDB database.
    /// </summary>
    /// <remarks>
    /// This value is created when the instance is constructed, if possible.
    /// If this value is <b>null</b>, check the App.config file's connection
    /// strings.
    /// </remarks>
    /// <value>
    /// The <see cref="NetDbDataProvider"/> instance if created, or <b>null</b>.
    /// </value>
    internal NetDbDataProvider? Provider => _provider;
    #endregion

    #region Public Methods / Functions
    /// <summary>
    /// Attempts to execute the supplied SQL statement.
    /// </summary>
    /// <param name="sqlToExecute">
    /// A string containing the SQL statement to be executed.
    /// </param>
    /// <returns>
    /// An integer indicating the number of affected rows if successful;
    /// otherwise, returns -1.
    /// </returns>
    public int ExecuteSql(string sqlToExecute)
    {
        int rowsAffected = -1;

        if (_provider != null)
        {
            IOperationResult<int> result = _provider.ExecuteSql(sqlToExecute);
            if (result.Success)
            {
                rowsAffected = result.DataContent;
            }

            CopyExceptions(result);
            result.Dispose();
        }

        return rowsAffected;
    }
    /// <summary>
    /// Attempts to execute the supplied SQL statement.
    /// </summary>
    /// <param name="sqlToExecute">
    /// A string containing the SQL statement to be executed.
    /// </param>
    /// <param name="cancellationToken">
    /// A token used to cancel the operation.
    /// </param>
    /// <returns>
    /// An integer indicating the number of affected rows if successful;
    /// otherwise, returns -1.
    /// </returns>
    public async Task<int> ExecuteSqlAsync(string sqlToExecute, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        int rowsAffected = -1;

        if (_provider != null)
        {
            IOperationResult<int> result = await _provider.ExecuteSqlAsync(sqlToExecute, cancellationToken).ConfigureAwait(false);
            if (cancellationToken.IsCancellationRequested)
            {
                result.Dispose();
                cancellationToken.ThrowIfCancellationRequested();
            }
            if (result.Success)
            {
                rowsAffected = result.DataContent;
            }

            CopyExceptions(result);
            result.Dispose();
        }

        return rowsAffected;
    }
    /// <summary>
    /// Executes the specified SQL stored procedure, with parameters.
    /// </summary>
    /// <param name="sqlText">
    /// A string containing the content of the parameterized SQL.
    /// </param>
    /// <param name="parameterList">
    /// An array of <see cref="NetDbParameter"/> instance containing the populated
    /// SQL Parameters to supply to the stored procedure.
    /// </param>
    /// <returns>
    /// An integer indicating the number of rows affected by the execution of
    /// the query, or -1 if the operation fails.
    /// </returns>
    public int ExecuteSql(string sqlText, NetDbParameter[] parameterList)
    {
        int rowsAffected = -1;

        if (_provider != null)
        {
            IOperationResult<int> result = _provider.ExecuteParameterizedSql(sqlText, parameterList);
            if (result.Success)
            {
                rowsAffected = result.DataContent;
            }

            CopyExceptions(result);
            result.Dispose();
        }

        return rowsAffected;
    }
    /// <summary>
    /// Executes the specified SQL stored procedure, with parameters.
    /// </summary>
    /// <param name="sql">
    /// A string containing the parameterized SQL string.
    /// </param>
    /// <param name="parameterList">
    /// An array of <see cref="NetDbParameter"/> instance containing the populated
    /// SQL Parameters to supply to the stored procedure.
    /// </param>
    /// <param name="cancellationToken">
    /// A token used to cancel the operation.
    /// </param>
    /// <returns>
    /// An integer indicating the number of rows affected by the execution of
    /// the query, or -1 if the operation fails.
    /// </returns>
    public async Task<int> ExecuteSqlAsync(string sql, NetDbParameter[] parameterList, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        int rowsAffected = -1;

        if (_provider != null)
        {
            IOperationResult<int> result = await _provider.ExecuteParameterizedSqlAsync(sql, parameterList, cancellationToken).ConfigureAwait(false);
            if (cancellationToken.IsCancellationRequested)
            {
                result.Dispose();
                cancellationToken.ThrowIfCancellationRequested();
            }
            if (result.Success)
            {
                rowsAffected = result.DataContent;
            }

            CopyExceptions(result);
            result.Dispose();
        }

        return rowsAffected;
    }
    /// <summary>
    /// Attempts to execute the specified SQL command text with the supplied
    /// parameters.
    /// </summary>
    /// <param name="sqlText">
    /// A string containing the SQL to be executed.
    /// </param>
    /// <param name="parameterList">
    /// An array of <see cref="NetDbParameter"/> instances to send to the command.
    /// </param>
    /// <returns>
    /// <b>true</b> if the operation executes successfully; otherwise, returns <b>false</b>.
    /// </returns>
    public bool ExecuteParameterizedSql(string sqlText, IEnumerable<NetDbParameter> parameterList)
    {
        bool success = false;

        if (_provider != null)
        {
            IOperationResult<int> result = _provider.ExecuteParameterizedSql(sqlText, parameterList);
            success = result.Success;
            CopyExceptions(result);
            result.Dispose();
        }
        return success;
    }
    /// <summary>
    /// Attempts to execute the specified SQL command text with the supplied
    /// parameters.
    /// </summary>
    /// <param name="sqlText">
    /// A string containing the SQL to be executed.
    /// </param>
    /// <param name="parameterList">
    /// An array of <see cref="NetDbParameter"/> instances to send to the command.
    /// </param>
    /// <param name="cancellationToken">
    /// A token used to cancel the operation.
    /// </param>
    /// <returns>
    /// <b>true</b> if the operation executes successfully; otherwise, returns <b>false</b>.
    /// </returns>
    public async Task<bool> ExecuteParameterizedSqlAsync(string sqlText, IEnumerable<NetDbParameter> parameterList,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        bool success = false;

        if (_provider != null)
        {
            IOperationResult<int> result = await _provider.ExecuteParameterizedSqlAsync(sqlText, parameterList, cancellationToken)
                .ConfigureAwait(false);
            if (cancellationToken.IsCancellationRequested)
            {
                result.Dispose();
                cancellationToken.ThrowIfCancellationRequested();
            }

            success = result.Success;
            CopyExceptions(result);
            result.Dispose();
        }
        return success;
    }
    /// <summary>
    /// Attempts to execute the specified SQL command text with the supplied
    /// parameters.
    /// </summary>
    /// <param name="storedProcedureName">
    /// A string containing the name of the stored procedure to be executed.
    /// </param>
    /// <param name="parameterList">
    /// An array of <see cref="NetDbParameter"/> instances to send to the command.
    /// </param>
    /// <returns>
    /// <b>true</b> if the operation executes successfully; otherwise, returns <b>false</b>.
    /// </returns>
    public bool ExecuteStoredProcedure(string storedProcedureName, IEnumerable<NetDbParameter> parameterList)
    {
        bool success = false;

        if (_provider != null)
        {
            IOperationResult<int> result = _provider.ExecuteStoredProcedure(storedProcedureName, parameterList);
            success = result.Success;
            CopyExceptions(result);
            result.Dispose();
        }
        return success;
    }
    /// <summary>
    /// Attempts to execute the specified SQL command text with the supplied
    /// parameters.
    /// </summary>
    /// <param name="storedProcedureName">
    /// A string containing the name of the stored procedure to be executed.
    /// </param>
    /// <param name="parameterList">
    /// An array of <see cref="NetDbParameter"/> instances to send to the command.
    /// </param>
    /// <param name="cancellationToken">
    /// A token used to cancel the operation.
    /// </param>
    /// <returns>
    /// <b>true</b> if the operation executes successfully; otherwise, returns <b>false</b>.
    /// </returns>
    public async Task<bool> ExecuteStoredProcedureAsync(string storedProcedureName, IEnumerable<NetDbParameter> parameterList,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        bool success = false;

        if (_provider != null)
        {
            IOperationResult<int> result = await _provider.ExecuteStoredProcedureAsync(storedProcedureName, parameterList, cancellationToken)
                .ConfigureAwait(false);
            if (cancellationToken.IsCancellationRequested)
            {
                result.Dispose();
                cancellationToken.ThrowIfCancellationRequested();
            }
            success = result.Success;
            CopyExceptions(result);
            result.Dispose();
        }
        return success;
    }
    /// <summary>
    /// Attempts to execute the specified query and return an <see cref="NetDbDataReader"/>
    /// instance containing the results.
    /// </summary>
    /// <param name="sqlToExecute">
    /// A string containing the SQL query to execute.
    /// </param>
    /// <returns>
    /// An <see cref="NetDbDataReader"/> containing the results for reading, or
    /// <b>null</b> if the query operation failed.
    /// </returns>
    public NetDbDataReader? GetReaderForQuery(string sqlToExecute)
    {
        NetDbDataReader? reader = null;
        if (_provider != null)
        {
            IOperationResult<NetDbDataReader> result = _provider.GetDataReader(sqlToExecute);
            if (result.Success)
            {
                reader = result.DataContent;
            }

            CopyExceptions(result);
            result.Dispose();
        }
        return reader;
    }
    /// <summary>
    /// Attempts to execute the specified query and return an <see cref="NetDbDataReader"/>
    /// instance containing the results.
    /// </summary>
    /// <param name="sqlToExecute">
    /// A string containing the SQL query to execute.
    /// </param>
    /// <param name="token">
    /// A token used to cancel the operation.
    /// </param>
    /// <returns>
    /// An <see cref="NetDbDataReader"/> containing the results for reading, or
    /// <b>null</b> if the query operation failed.
    /// </returns>
    public async Task<NetDbDataReader?> GetReaderForQueryAsync(string sqlToExecute, CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        NetDbDataReader? reader = null;

        if (_provider != null)
        {
            IOperationResult<NetDbDataReader> result = await _provider.GetDataReaderAsync(sqlToExecute, token)
                .ConfigureAwait(false);
            if (token.IsCancellationRequested)
            {
                result.Dispose();
                token.ThrowIfCancellationRequested();
            }
            if (result.Success)
            {
                reader = result.DataContent;
            }

            CopyExceptions(result);
            result.Dispose();
        }

        return reader;
    }
    /// <summary>
    /// Attempts to execute the specified stored procedure and return an <see cref="NetDbDataReader"/>
    /// instance containing the results.
    /// </summary>
    /// <param name="commandText">
    /// A string containing the SQL text for the parameterized query.
    /// </param>
    /// <param name="sqlParamsList">
    /// A <see cref="List{T}"/> of <see cref="NetDbParameter"/> instances defined
    /// and populated for the stored procedure.
    /// </param>
    /// <returns>
    /// An <see cref="NetDbDataReader"/> containing the results for reading, or
    /// <b>null</b> if the query operation failed.
    /// </returns>
    public NetDbDataReader? GetReaderForParameterizedCommandText(string commandText,
        IEnumerable<NetDbParameter>? sqlParamsList)
    {
        NetDbDataReader? reader = null;

        if (_provider != null)
        {
            NetDbCommand command = new NetDbCommand
            {
                CommandText = commandText
            };
            IOperationResult<NetDbDataReader?> result = _provider.GetReaderForParameterizedCommand(command,
                sqlParamsList);
            if (result.Success)
            {
                reader = result.DataContent;
            }

            CopyExceptions(result);
            result.Dispose();

        }
        return reader;
    }
    /// <summary>
    /// Attempts to execute the specified stored procedure and return an <see cref="NetDbDataReader"/>
    /// instance containing the results.
    /// </summary>
    /// <param name="commandText">
    /// A string containing the SQL text for the parameterized query.
    /// </param>
    /// <param name="sqlParamsList">
    /// A <see cref="List{T}"/> of <see cref="NetDbParameter"/> instances defined
    /// and populated for the stored procedure.
    /// </param>
    /// <param name="cancellationToken">
    /// A token used to cancel the operation.
    /// </param>
    /// <returns>
    /// An <see cref="NetDbDataReader"/> containing the results for reading, or
    /// <b>null</b> if the query operation failed.
    /// </returns>
    public async Task<NetDbDataReader?> GetReaderForParameterizedCommandTextAsync(string? commandText,
        IEnumerable<NetDbParameter>? sqlParamsList, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        NetDbDataReader? reader = null;

        if (_provider != null)
        {
            NetDbCommand command = new NetDbCommand(commandText);
            IOperationResult<NetDbDataReader?> result = await _provider.GetReaderForParameterizedCommandAsync(command,
                sqlParamsList, cancellationToken).ConfigureAwait(false);
            if (cancellationToken.IsCancellationRequested)
            {
                result.Dispose();
                command.Dispose();
                cancellationToken.ThrowIfCancellationRequested();
            }

            if (result.Success)
            {
                reader = result.DataContent;
            }

            CopyExceptions(result);
            result.Dispose();
            command.Dispose();
        }
        return reader;
    }
    /// <summary>
    /// Attempts to execute the specified stored procedure and return an <see cref="NetDbDataReader"/>
    /// instance containing the results.
    /// </summary>
    /// <param name="storedProcedure">
    /// A string containing the name of the stored procedure to execute.
    /// </param>
    /// <param name="sqlParamsList">
    /// A <see cref="List{T}"/> of <see cref="NetDbParameter"/> instances defined
    /// and populated for the stored procedure.
    /// </param>
    /// <returns>
    /// An <see cref="NetDbDataReader"/> containing the results for reading, or
    /// <b>null</b> if the query operation failed.
    /// </returns>
    public NetDbDataReader? GetReaderForParameterizedStoredProcedure(string storedProcedure,
        IEnumerable<NetDbParameter> sqlParamsList)
    {
        NetDbDataReader? reader = null;

        if (_provider != null)
        {
            NetDbCommand command = new NetDbCommand(storedProcedure);
            IOperationResult<NetDbDataReader?> result = _provider.GetReaderForStoredProcedure(
                command,
                sqlParamsList);
            if (result.Success)
            {
                reader = result.DataContent;
            }

            CopyExceptions(result);
            result.Dispose();
            command.Dispose();
        }
        return reader;
    }
    /// <summary>
    /// Attempts to execute the specified stored procedure and return an <see cref="NetDbDataReader"/>
    /// instance containing the results.
    /// </summary>
    /// <param name="storedProcedure">
    /// A string containing the name of the stored procedure to execute.
    /// </param>
    /// <param name="sqlParamsList">
    /// A <see cref="List{T}"/> of <see cref="NetDbParameter"/> instances defined
    /// and populated for the stored procedure.
    /// </param>
    /// <param name="cancellationToken">
    /// A token used to cancel the operation.
    /// </param>
    /// <returns>
    /// An <see cref="NetDbDataReader"/> containing the results for reading, or
    /// <b>null</b> if the query operation failed.
    /// </returns>
    public async Task<NetDbDataReader?> GetReaderForParameterizedStoredProcedureAsync(string storedProcedure,
        IEnumerable<NetDbParameter>? sqlParamsList, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        NetDbDataReader? reader = null;

        if (_provider != null)
        {
            NetDbCommand command = new NetDbCommand(storedProcedure);
            IOperationResult<NetDbDataReader?> result = await _provider.GetReaderForStoredProcedureAsync(
                command,
                sqlParamsList,
                cancellationToken).ConfigureAwait(false);
            if (cancellationToken.IsCancellationRequested)
            {
                result.Dispose();
                command.Dispose();
                cancellationToken.ThrowIfCancellationRequested();
            }

            if (result.Success)
            {
                reader = result.DataContent;
            }

            CopyExceptions(result);
            result.Dispose();
            command.Dispose();
        }
        return reader;
    }
    /// <summary>
    /// Attempts to execute the specified stored procedure and return an <see cref="NetDbDataReader"/>
    /// instance containing the results.
    /// </summary>
    /// <param name="storedProcedure">
    /// A string containing the name of the stored procedure to execute.
    /// </param>
    /// <param name="sqlParamsList">
    /// A <see cref="List{T}"/> of <see cref="NetDbParameter"/> instances defined
    /// and populated for the stored procedure.
    /// </param>
    /// <returns>
    /// An <see cref="NetDbDataReader"/> containing the results for reading, or
    /// <b>null</b> if the query operation failed.
    /// </returns>
    public NetDbDataReader? GetMultiResultSetReaderForParameterizedCommand(string storedProcedure,
        IEnumerable<NetDbParameter>? sqlParamsList)
    {
        NetDbDataReader? reader = null;

        if (_provider != null && sqlParamsList != null)
        {
            NetDbCommand command = new NetDbCommand(storedProcedure);
            command.CommandType = System.Data.CommandType.StoredProcedure;

            IOperationResult<NetDbDataReader?> result = _provider.GetMultiResultSetReaderForParameterizedCommand(
                command,
                sqlParamsList);

            if (result.Success)
            {
                reader = result.DataContent;
            }

            CopyExceptions(result);
            result.Dispose();
            command.Dispose();

        }
        return reader;
    }
    /// <summary>
    /// Attempts to execute the specified stored procedure and return an <see cref="NetDbDataReader"/>
    /// instance containing the results.
    /// </summary>
    /// <param name="storedProcedure">
    /// A string containing the name of the stored procedure to execute.
    /// </param>
    /// <param name="sqlParamsList">
    /// A <see cref="List{T}"/> of <see cref="NetDbParameter"/> instances defined
    /// and populated for the stored procedure.
    /// </param>
    /// <param name="cancellationToken">
    /// A token used to cancel the operation.
    /// </param>
    /// <returns>
    /// An <see cref="NetDbDataReader"/> containing the results for reading, or
    /// <b>null</b> if the query operation failed.
    /// </returns>
    public async Task<NetDbDataReader?> GetMultiResultSetReaderForParameterizedCommandAsync(string storedProcedure,
        IEnumerable<NetDbParameter> sqlParamsList, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        NetDbDataReader? reader = null;

        if (_provider != null)
        {
            NetDbCommand command = new NetDbCommand(storedProcedure);
            command.CommandType = System.Data.CommandType.StoredProcedure;

            IOperationResult<NetDbDataReader?> result = await _provider.GetMultiResultSetReaderForParameterizedCommandAsync(command,
                sqlParamsList, cancellationToken).ConfigureAwait(false);
            if (cancellationToken.IsCancellationRequested)
            {
                result.Dispose();
                command.Dispose();
                cancellationToken.ThrowIfCancellationRequested();
            }

            if (result.Success)
            {
                reader = result.DataContent;
            }

            CopyExceptions(result);
            result.Dispose();
            command.Dispose();

        }
        return reader;
    }
    /// <summary>
    /// Attempts to execute the specified stored procedure and return an <see cref="NetDbDataReader"/>
    /// instance containing the results.
    /// </summary>
    /// <param name="storedProcedure">
    /// A string containing the name of the stored procedure to execute.
    /// </param>
    /// <param name="sqlParamsList">
    /// A <see cref="List{T}"/> of <see cref="NetDbParameter"/> instances defined
    /// and populated for the stored procedure.
    /// </param>
    /// <param name="cancellationToken">
    /// A token used to cancel the operation.
    /// </param>
    /// <returns>
    /// An <see cref="NetDbDataReader"/> containing the results for reading, or
    /// <b>null</b> if the query operation failed.
    /// </returns>
    public async Task<NetDbDataReader?> GetReaderForParameterizedCommandAsync(string storedProcedure,
        IEnumerable<NetDbParameter> sqlParamsList, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        NetDbDataReader? reader = null;

        if (_provider != null)
        {
            NetDbCommand command = new NetDbCommand(storedProcedure);
            command.CommandType = System.Data.CommandType.StoredProcedure;

            IOperationResult<NetDbDataReader?> result = await _provider.GetReaderForParameterizedCommandAsync(
                command,
                sqlParamsList,
                cancellationToken).ConfigureAwait(false);
            if (cancellationToken.IsCancellationRequested)
            {
                result.Dispose();
                command.Dispose();
                cancellationToken.ThrowIfCancellationRequested();
            }

            if (result.Success)
            {
                reader = result.DataContent;
            }

            CopyExceptions(result);
            result.Dispose();
            command.Dispose();

        }

        return reader;
    }
    /// <summary>
    /// Attempts to execute the specified query and return an <see cref="NetDbDataReader"/>
    /// instance containing the multiple result sets that were returned.
    /// </summary>
    /// <param name="sqlToExecute">
    /// A string containing the SQL query to execute.
    /// </param>
    /// <returns>
    /// An <see cref="NetDbDataReader"/> containing the results for reading, or
    /// <b>null</b> if the query operation failed.
    /// </returns>
    public NetDbDataReader? GetReaderForMultipleResultSets(string sqlToExecute)
    {
        NetDbDataReader? reader = null;

        if (_provider != null)
        {
            IOperationResult<NetDbDataReader?> result = _provider.GetReaderForMultiResultQuery(sqlToExecute);
            if (result.Success)
            {
                reader = result.DataContent;
            }

            CopyExceptions(result);
            result.Dispose();
        }

        return reader;
    }
    /// <summary>
    /// Attempts to execute the specified query and return an <see cref="NetDbDataReader"/>
    /// instance containing the multiple result sets that were returned.
    /// </summary>
    /// <param name="sqlToExecute">
    /// A string containing the SQL query to execute.
    /// </param>
    /// <param name="cancellationToken">
    /// A token used to cancel the operation.
    /// </param>
    /// <returns>
    /// An <see cref="NetDbDataReader"/> containing the results for reading, or
    /// <b>null</b> if the query operation failed.
    /// </returns>
    public async Task<NetDbDataReader?> GetReaderForMultipleResultSetsAsync(string sqlToExecute,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        NetDbDataReader? reader = null;

        if (_provider != null)
        {
            IOperationResult<NetDbDataReader?> result = await _provider.GetReaderForMultiResultQueryAsync(sqlToExecute,
                cancellationToken).ConfigureAwait(false);
            if (cancellationToken.IsCancellationRequested)
            {
                result.Dispose();
                cancellationToken.ThrowIfCancellationRequested();
            }
            if (result.Success)
            {
                reader = result.DataContent;
            }

            CopyExceptions(result);
            result.Dispose();
        }

        return reader;
    }
    #endregion

    #region Protected Methods / Functions
    /// <summary>
    /// Creates the parameter list for the specified parameter name and value.
    /// </summary>
    /// <param name="parameterName">
    /// A string containing the name of the parameter.
    /// </param>
    /// <param name="parameterValue">
    /// An object containing the boxed parameter value.
    /// </param>
    /// <returns>
    /// An array of <see cref="NetDbParameter"/> instance(s).
    /// </returns>
    protected static NetDbParameter[] CreateParameterList(string parameterName, object parameterValue)
    {
        return new[] { CreateParameter(parameterName, parameterValue) };
    }
    /// <summary>
    /// Creates the parameter list for the specified parameter name and value pairs.
    /// </summary>
    /// <param name="firstParameterName">
    /// A string containing the name of the first parameter.
    /// </param>
    /// <param name="firstParameterValue">
    /// An object containing the first boxed parameter value.
    /// </param>
    /// <param name="secondParameterName">
    /// A string containing the name of the second parameter.
    /// </param>
    /// <param name="secondParameterValue">
    /// An object containing the second boxed parameter value.
    /// </param>
    /// <returns>
    /// An array of <see cref="NetDbParameter"/> instance(s).
    /// </returns>
    protected static NetDbParameter[] CreateParameterList(string firstParameterName, object firstParameterValue,
        string secondParameterName, object secondParameterValue)
    {
        return new[]
        {
        CreateParameter(firstParameterName, firstParameterValue),
        CreateParameter(secondParameterName, secondParameterValue)
    };
    }
    /// <summary>
    /// Creates the parameter list for the specified parameter name and value pairs.
    /// </summary>
    /// <param name="firstParameterName">
    /// A string containing the name of the first parameter.
    /// </param>
    /// <param name="firstParameterValue">
    /// An object containing the first boxed parameter value.
    /// </param>
    /// <param name="secondParameterName">
    /// A string containing the name of the second parameter.
    /// </param>
    /// <param name="secondParameterValue">
    /// An object containing the second boxed parameter value.
    /// </param>
    /// <param name="thirdParameterName">
    /// A string containing the name of the third parameter.
    /// </param>
    /// <param name="thirdParameterValue">
    /// An object containing the third boxed parameter value.
    /// </param>
    /// <returns>
    /// An array of <see cref="NetDbParameter"/> instance(s).
    /// </returns>
    protected static NetDbParameter[] CreateParameterList(string firstParameterName, object firstParameterValue,
        string secondParameterName, object secondParameterValue,
        string thirdParameterName, object thirdParameterValue)
    {
        return new[]
        {
        CreateParameter(firstParameterName, firstParameterValue),
        CreateParameter(secondParameterName, secondParameterValue),
        CreateParameter(thirdParameterName, thirdParameterValue)
    };
    }
    /// <summary>
    /// Creates the <see cref="NetDbParameter"/> instance for the provided
    /// parameter name and value.
    /// </summary>
    /// <param name="name">
    /// A string containing the name of the parameter.
    /// </param>
    /// <param name="value">
    /// The value to assign to the parameter.
    /// </param>
    /// <returns>
    /// The <see cref="NetDbParameter"/> instance to use.
    /// </returns>
    protected static NetDbParameter CreateParameter(string name, string? value)
    {
        NetDbParameter parameter = new NetDbParameter(name, value);

        if (value != null)
        {
            value = value.Replace(CharacterConstants.SingleQuote, CharacterConstants.SingleQuote + CharacterConstants.SingleQuote);
        }

        if (value == null)
        {
            parameter.IsNullable = true;
            parameter.Value = DBNull.Value;
        }
        return parameter;
    }
    /// <summary>
    /// Creates the <see cref="NetDbParameter"/> instance for the provided
    /// parameter name and value.
    /// </summary>
    /// <param name="name">
    /// A string containing the name of the parameter.
    /// </param>
    /// <param name="value">
    /// The value to assign to the parameter.
    /// </param>
    /// <returns>
    /// The <see cref="NetDbParameter"/> instance to use.
    /// </returns>
    protected static NetDbParameter CreateParameter(string name, object? value)
    {
        NetDbParameter parameter = new NetDbParameter(name, value);
        if (value == null)
        {
            parameter.IsNullable = true;
            parameter.Value = DBNull.Value;
        }
        else if (value is decimal)
        {
            parameter.DbType = System.Data.DbType.Decimal;
            parameter.Precision = 18;
            parameter.Scale = 2;
        }
        else if (value is string stringValue)
        {
            parameter = CreateParameter(name, stringValue);
        }

        return parameter;
    }
    /// <summary>
    /// Creates the <see cref="NetDbParameter"/> instance for the provided
    /// parameter name and value.
    /// </summary>
    /// <param name="name">
    /// A string containing the name of the parameter.
    /// </param>
    /// <param name="value">
    /// The value to assign to the parameter.
    /// </param>
    /// <typeparamref name="T">The data type of the parameter.</typeparamref>
    /// <returns>
    /// The <see cref="NetDbParameter"/> instance to use.
    /// </returns>
    protected static NetDbParameter CreateParameter<T>(string name, T value)
    {
        NetDbParameter parameter = new NetDbParameter(name, value);
        if (value == null)
        {
            parameter.IsNullable = true;
            parameter.Value = DBNull.Value;
        }
        else if (value is decimal)
        {
            parameter.DbType = System.Data.DbType.Decimal;
            parameter.Precision = 18;
            parameter.Scale = 2;
        }
        else if (value is string)
        {
            parameter = CreateParameter(name, (string)(object)value);
        }

        return parameter;
    }
    #endregion
}

