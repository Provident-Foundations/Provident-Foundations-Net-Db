using Provident.Foundations.Abstractions;
using Provident.Foundations.Common;
using Provident.Foundations.NetDb;

namespace NetDb.Management.Studio.MainUI;

/// <summary>
/// Provides the management properties, methods, and functions for managing a NetDb <see cref="Database"/> instance.
/// </summary>
internal sealed class DatabaseInstanceManager : DisposableObjectBase
{
    #region Private Member Declarations
    /// <summary>
    /// The reference to the database instance.
    /// </summary>
    private Database? _database;
    #endregion

    #region Constructor / Dispose Methods
    /// <summary>
    /// Initializes a new instance of the <see cref="DatabaseInstanceManager"/> class.
    /// </summary>
    /// <remarks>
    /// This is the default constructor.
    /// </remarks>
    public DatabaseInstanceManager()
    {

    }

    /// <summary>
    /// Cleans up any resources being used by the <see cref="DatabaseInstanceManager"/> instance.
    /// </summary>
    /// <param name="disposing"></param>
    protected override void Dispose(bool disposing)
    {
        if (!IsDisposed && disposing)
        {
            _database?.Dispose();
        }
        _database = null;
        base.Dispose(disposing);
    }
    #endregion

    #region Public Properties
    /// <summary>
    /// Gets the reference to the underlying database.
    /// </summary>
    /// <value>
    /// The <see cref="Database"/> being managed; otherwise, <b>null</b> if no database is open.
    /// </value>
    public Database? Database => _database;

    /// <summary>
    /// Gets the name of the database file, if one is open.
    /// </summary>
    /// <value>
    /// A string containing the path and name of the database file.
    /// </value>
    public string? DatabaseFileName
    {
        get
        {
            if (_database is not null)
                return _database.FileName;
            else
                return null;
        }
    }

    /// <summary>
    /// Gets a value indicating whether the database instance is currently open.
    /// </summary>
    /// <value>
    /// <b>true</b> if the database instance is currently open; otherwise, <b>false</b>.
    /// </value>
    public bool IsOpen => _database is not null;
    #endregion

    #region Public Methods / Functions
    /// <summary>
    /// Shows down all operations, closes all that can be closed and clears memory in preparation to 
    /// exit the application.
    /// </summary>
    public void Shutdown()
    {
        if (_database is not null)
        {

            // Write all changes to disk.
            _database.Checkpoint();
            _database.Clear();
            _database.Dispose();
            _database = null;
            GC.Collect();
        }
    }
    public void CloseDatabase()
    {
        if (_database is not null)
        {
            _database.Dispose();
        }
    }
    /// <summary>
    /// Closes the database if open, and releases the related resources.
    /// </summary>
    /// <returns>
    /// An <see cref="OperationResult"/> containing the result of the operation.  If an error occurs
    /// during the last save, the database will close anyway, but return an error message and related
    /// exceptions.
    /// </returns>
    public async Task<OperationResult> CloseDatabaseAsync()
    {
        OperationResult result = new OperationResult();

        if (_database is not null)
        {
            // Make sure the latest data is written.
            try
            {
                await _database.CheckpointAsync();
                result.Success = true;
            }
            catch (Exception ex)
            {
                result.AddException(ex);
                result.Success = false;
            }
            try
            {
                _database.Dispose();
                result.Success = true;
            }
            catch (Exception ex)
            {
                result.AddException(ex);
                result.Message = "The database closed, but its final checkpoint failed. Reopen it to recover the log.";
                result.Success = false;
            }
        }
        _database = null;

        return result;
    }

    /// <summary>
    /// Creates a new database file.
    /// </summary>
    /// <param name="newDatabaseFileName">
    /// A string containing the path and name of the new database file to create.
    /// </param>
    /// <returns>
    /// An <see cref="OperationResult"/> containing the result of the operation.
    /// </returns>
    public async Task<OperationResult> CreateNewDatabaseAsync(string newDatabaseFileName)
    {
        OperationResult result = new OperationResult();
        OperationResult? closeResult = null;

        // Do nothing if the specified file is already open.
        if (_database is not null)
        {
            closeResult = await CloseDatabaseAsync();
        }
        if (closeResult is null || closeResult.Success)
        {
            try
            {
                _database = new Database(newDatabaseFileName);
                await _database.CheckpointAsync();
                result.Success = true;
            }
            catch(Exception ex)
            {
                result.AddException(ex);
                result.Success = false;
                if (_database is not null)
                {
                    await _database.DisposeAsync();
                }
                _database = null;
            }
        }

        return result;
    }

    /// <summary>
    /// Opens the specified database file.
    /// </summary>
    /// <param name="databaseFileName">
    /// A string containing the path and name of the database file to open.
    /// </param>
    /// <returns>
    /// An <see cref="OperationResult"/> containing the result of the operation.
    /// </returns>
    public async Task<OperationResult> OpenDatabaseAsync(string databaseFileName)
    {
        OperationResult result = new OperationResult();
        OperationResult? closeResult = null;

        // Do nothing if the specified file is already open.
        if (_database is not null)
        {
            closeResult = await CloseDatabaseAsync();
        }
        if (closeResult is null || closeResult.Success)
        {
            try
            {
                _database = new Database(databaseFileName);
                result.Success = true;
                if (_database.DiscardedLogTailBytes > 0)
                {
                    result.Message = $"Recovery removed {_database.DiscardedLogTailBytes} incomplete log bytes. " +
                        "A damaged record length can also appear incomplete. Review the database before continuing.";
                }
            }
            catch (Exception ex)
            {
                result.AddException(ex);
                result.Success = false;
                if (_database is not null)
                {
                    await _database.DisposeAsync();
                }
                _database = null;
            }
        }

        return result;
    }

    #endregion

    #region
    #endregion

    #region
    #endregion


}
