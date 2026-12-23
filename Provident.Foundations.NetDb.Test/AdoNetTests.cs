using System.Data;
using System.Data.Common;
using Provident.Foundations.NetDb.Data;

namespace Provident.Foundations.NetDb.Test;

/// <summary>
/// The ADO.NET provider: connections, commands, parameters, readers, the factory and the adapter,
/// used as code written for any ADO.NET database would use them.
/// </summary>
public sealed class AdoNetTests : IDisposable
{
    private readonly string path = Path.Combine(Path.GetTempPath(), $"fakedb-ado-{Guid.NewGuid():N}.fakedb");

    /// <summary>
    /// Deletes the test's files.
    /// </summary>
    public void Dispose()
    {
        foreach (string file in new[] { path, path + ".log", path + ".tmp" })
        {
            File.Delete(file);
        }
    }

    /// <summary>
    /// Runs a script on a connection, as plain ADO.NET code does.
    /// </summary>
    /// <param name="connection">The open connection.</param>
    /// <param name="sql">The script.</param>
    /// <returns>
    /// What <see cref="DbCommand.ExecuteNonQuery"/> returns.
    /// </returns>
    private static int Run(DbConnection connection, string sql)
    {
        using DbCommand command = connection.CreateCommand();
        command.CommandText = sql;
        return command.ExecuteNonQuery();
    }

    /// <summary>
    /// Reads one value, as plain ADO.NET code does.
    /// </summary>
    /// <param name="connection">The open connection.</param>
    /// <param name="sql">The query.</param>
    /// <returns>
    /// What <see cref="DbCommand.ExecuteScalar"/> returns.
    /// </returns>
    private static object? Scalar(DbConnection connection, string sql)
    {
        using DbCommand command = connection.CreateCommand();
        command.CommandText = sql;
        return command.ExecuteScalar();
    }

    [Fact]
    public void Commands_RunThroughTheAbstractAdoNetTypes()
    {
        using Database db = new Database();
        using DbConnection connection = new NetDbConnection(db);
        connection.Open();

        Assert.Equal(0, Run(connection, "CREATE TABLE p (id INT IDENTITY(1, 1) PRIMARY KEY, name VARCHAR(20) NOT NULL, born DATETIME)"));
        using DbCommand insert = connection.CreateCommand();
        insert.CommandText = "INSERT INTO p (name, born) VALUES (@name, @born)";
        DbParameter name = insert.CreateParameter(), born = insert.CreateParameter();
        (name.ParameterName, born.ParameterName) = ("@name", "born");
        insert.Parameters.Add(name);
        insert.Parameters.Add(born);
        foreach ((string n, object b) in new[] { ("Ada", (object)new DateTime(1815, 12, 10)), ("Alan", DBNull.Value) })
        {
            (name.Value, born.Value) = (n, b);
            Assert.Equal(1, insert.ExecuteNonQuery());
        }

        using DbCommand select = connection.CreateCommand();
        select.CommandText = "SELECT id, name, born FROM p ORDER BY id";
        using DbDataReader reader = select.ExecuteReader();
        Assert.Equal(["id", "name", "born"], Enumerable.Range(0, reader.FieldCount).Select(reader.GetName));
        Assert.Equal(typeof(DateTime), reader.GetFieldType(2));
        Assert.True(reader.Read());
        Assert.Equal((1, "Ada", new DateTime(1815, 12, 10)), (reader.GetInt32(0), reader.GetString(1), reader.GetFieldValue<DateTime>(2)));
        Assert.True(reader.Read());
        Assert.True(reader.IsDBNull(2));
        Assert.False(reader.Read());
        Assert.Equal(-1, reader.RecordsAffected);
    }

    [Fact]
    public void ExecuteScalar_TellsNullFromNoRows()
    {
        using Database db = new Database();
        using NetDbConnection connection = new NetDbConnection(db);
        connection.Open();
        Run(connection, "CREATE TABLE t (a INT); INSERT INTO t VALUES (NULL)");

        Assert.Equal(DBNull.Value, Scalar(connection, "SELECT a FROM t"));
        Assert.Null(Scalar(connection, "SELECT a FROM t WHERE 1 = 0"));
        Assert.Equal(1, Scalar(connection, "SELECT COUNT(*) FROM t"));
    }

    [Fact]
    public void ExecuteScalar_ReadsTheFirstResultSet()
    {
        using Database db = new Database();
        using NetDbConnection connection = new NetDbConnection(db);
        connection.Open();

        Assert.Equal(1, Scalar(connection, "SELECT 1; SELECT 2"));
    }

    [Fact]
    public void GetDateTimeNullable_ReturnsNullForDatabaseNull()
    {
        using Database db = new Database();
        using NetDbConnection connection = new NetDbConnection(db);
        connection.Open();
        Run(connection, "CREATE TABLE t (id INT, born DATETIME); INSERT INTO t VALUES (1, '2024-02-29 12:34:56'), (2, NULL)");
        using NetDbCommand command = new NetDbCommand("SELECT born FROM t ORDER BY id", connection);
        using NetDbDataReader reader = command.ExecuteReader();

        Assert.True(reader.Read());
        Assert.Equal(new DateTime(2024, 2, 29, 12, 34, 56), reader.GetDateTimeNullable(0));
        Assert.True(reader.Read());
        Assert.Null(reader.GetDateTimeNullable(0));
        Assert.False(reader.Read());
    }

    [Fact]
    public void ExecuteScalar_NowReturnsUtcTime()
    {
        using Database db = new Database();
        using NetDbConnection connection = new NetDbConnection(db);
        connection.Open();
        DateTime before = DateTime.UtcNow;
        DateTime value = Assert.IsType<DateTime>(Scalar(connection, "SELECT NOW()"));
        DateTime after = DateTime.UtcNow;

        Assert.InRange(value.Ticks, before.Ticks, after.Ticks);
    }

    [Fact]
    public void AScriptWithSeveralResults_IsReadOneResultSetAtATime()
    {
        using Database db = new Database();
        using NetDbConnection connection = new NetDbConnection(db);
        connection.Open();
        using NetDbCommand command = connection.CreateCommand();
        command.CommandText = """
                              CREATE TABLE t (id INT IDENTITY(1, 1), v INT);
                              INSERT INTO t (v) OUTPUT INSERTED.id VALUES (10), (20);
                              UPDATE t SET v = v + 1 WHERE id = 2;
                              SELECT v FROM t ORDER BY v
                              """;

        using NetDbDataReader reader = command.ExecuteReader();
        Assert.Equal(3, reader.RecordsAffected);
        Assert.Equal([1, 2], ReadInts(reader));
        Assert.True(reader.NextResult());
        Assert.Equal([10, 21], ReadInts(reader));
        Assert.False(reader.NextResult());

        static List<int> ReadInts(DbDataReader r)
        {
            List<int> values = new List<int>();
            while (r.Read())
            {
                values.Add(r.GetInt32(0));
            }

            return values;
        }
    }

    [Fact]
    public void ExecuteNonQuery_CountsChangedRows_AndIsMinusOneForReads()
    {
        using Database db = new Database();
        using NetDbConnection connection = new NetDbConnection(db);
        connection.Open();
        Run(connection, "CREATE TABLE t (a INT)");

        Assert.Equal(3, Run(connection, "INSERT INTO t VALUES (1), (2), (3)"));
        Assert.Equal(2, Run(connection, "DELETE FROM t WHERE a > 1"));
        Assert.Equal(-1, Run(connection, "SELECT * FROM t"));
    }

    [Fact]
    public void Parameters_MatchByNameWithOrWithoutPrefix_AndConvertToTheirDbType()
    {
        using Database db = new Database();
        using NetDbConnection connection = new NetDbConnection(db);
        connection.Open();
        Run(connection, "CREATE TABLE t (id INT, flag BIT)");
        using NetDbCommand command = new NetDbCommand("INSERT INTO t VALUES (:id, @flag)", connection);
        command.Parameters.Add(new NetDbParameter("ID", "42") { DbType = DbType.Int32 });
        command.Parameters.AddWithValue("$flag", true);

        command.ExecuteNonQuery();

        Assert.Equal(42, db.Scalar("SELECT id FROM t WHERE flag = 1"));
        Assert.True(command.Parameters.Contains("@id"));
        Assert.Equal(DbType.Boolean, command.Parameters["flag"].DbType);
    }

    [Fact]
    public void BadParameters_AreRefusedBeforeAnythingChanges()
    {
        using Database db = new Database();
        using NetDbConnection connection = new NetDbConnection(db);
        connection.Open();
        Run(connection, "CREATE TABLE t (id INT)");
        using NetDbCommand command = new NetDbCommand("INSERT INTO t VALUES (@id)", connection);
        NetDbParameter id = command.Parameters.Add(new NetDbParameter("@id", "x") { DbType = DbType.Int32 });

        Assert.StartsWith("Parameter @id:", Assert.Throws<InvalidOperationException>(() => command.ExecuteNonQuery()).Message);
        id.Direction = ParameterDirection.Output;
        Assert.Throws<NotSupportedException>(() => command.ExecuteNonQuery());
        Assert.Equal(0, db.Scalar("SELECT COUNT(*) FROM t"));
    }

    [Fact]
    public void AFailingCommand_ChangesNothing()
    {
        using Database db = new Database();
        using NetDbConnection connection = new NetDbConnection(db);
        connection.Open();
        Run(connection, "CREATE TABLE t (id INT PRIMARY KEY)");

        var e = Assert.Throws<InvalidOperationException>(() => Run(connection, "INSERT INTO t VALUES (1);\nINSERT INTO t VALUES (1)"));

        Assert.StartsWith("Line 2:", e.Message);
        Assert.Equal(0, Scalar(connection, "SELECT COUNT(*) FROM t"));
    }

    [Fact]
    public void Commands_NeedAnOpenConnection()
    {
        using Database db = new Database();
        using NetDbConnection connection = new NetDbConnection(db);
        using NetDbCommand command = connection.CreateCommand();
        command.CommandText = "SELECT 1";

        Assert.Equal(ConnectionState.Closed, connection.State);
        Assert.Throws<InvalidOperationException>(() => command.ExecuteScalar());
        connection.Open();
        Assert.Throws<InvalidOperationException>(connection.Open);
        Assert.Equal(1, command.ExecuteScalar());
    }

    [Fact]
    public void ClosingAConnection_LeavesAGivenDatabaseOpen()
    {
        using Database db = new Database();
        using (NetDbConnection connection = new NetDbConnection(db))
        {
            connection.Open();
            Run(connection, "CREATE TABLE t (a INT)");
        }

        Assert.Equal(["t"], db.TableNames);
    }

    [Fact]
    public void PrivateMemoryDatabases_AreNotShared_AndVanishOnClose()
    {
        using NetDbConnection first = new NetDbConnection("Data Source=:memory:");
        using NetDbConnection second = new NetDbConnection("Data Source=:memory:");
        first.Open();
        second.Open();
        Run(first, "CREATE TABLE t (a INT)");

        Assert.Equal(1, first.InnerDatabase!.Count);
        Assert.Equal(0, second.InnerDatabase!.Count);
        first.Close();
        first.Open();
        Assert.Equal(0, first.InnerDatabase!.Count);
    }

    [Fact]
    public void NamedMemoryDatabases_AreSharedWhileAnyConnectionIsOpen()
    {
        string connectionString = $"Data Source=shared-{Guid.NewGuid():N};Mode=Memory";
        using NetDbConnection first = new NetDbConnection(connectionString);
        using NetDbConnection second = new NetDbConnection(connectionString.ToUpperInvariant());
        first.Open();
        second.Open();
        Run(first, "CREATE TABLE t (a INT); INSERT INTO t VALUES (7)");

        Assert.Equal(7, Scalar(second, "SELECT a FROM t"));
        first.Close();
        second.Close();
        second.Open();
        Assert.Equal(0, second.InnerDatabase!.Count);
    }

    [Fact]
    public void FileDatabases_AreSharedInTheProcess_AndSavedWhenTheLastConnectionCloses()
    {
        using (NetDbConnection first = new NetDbConnection($"Data Source={path}"))
        using (NetDbConnection second = new NetDbConnection($"Filename={path}"))
        {
            first.Open();
            second.Open();
            Assert.Same(first.InnerDatabase, second.InnerDatabase);
            Assert.Equal(Path.GetFullPath(path), first.DataSource);
            Run(first, "CREATE TABLE t (a INT); INSERT INTO t VALUES (1)");
            Run(second, "INSERT INTO t VALUES (2)");
        }

        using Database db = new Database(path);
        Assert.Equal(2, db.Scalar("SELECT COUNT(*) FROM t"));
    }

    [Fact]
    public void ConnectionStrings_RefuseUnknownKeywordsAndModes()
    {
        NetDbConnectionStringBuilder builder = new NetDbConnectionStringBuilder("datasource=x.db;mode=memory");

        Assert.Equal(("x.db", NetDbOpenMode.Memory), (builder.DataSource, builder.Mode));
        Assert.Equal("Data Source=x.db;Mode=Memory", builder.ConnectionString);
        Assert.Throws<ArgumentException>(() => new NetDbConnectionStringBuilder("Server=x"));
        Assert.Throws<ArgumentException>(() => new NetDbConnectionStringBuilder("Mode=ReadOnly"));
        Assert.Throws<InvalidOperationException>(new NetDbConnection("").Open);
    }

    [Fact]
    public void Transactions_AreRefusedForNow()
    {
        using Database db = new Database();
        using NetDbConnection connection = new NetDbConnection(db);
        connection.Open();

        Assert.Throws<NotSupportedException>(() => connection.BeginTransaction());
    }

    [Fact]
    public async Task CancelStopsAsyncCommandWaitingForDatabaseLock()
    {
        using Database db = new Database();
        db.Execute("CREATE TABLE t (n INT)");
        using NetDbConnection connection = new NetDbConnection(db);
        connection.Open();
        using NetDbCommand command = new NetDbCommand("SELECT COUNT(*) FROM t", connection);
        using ManualResetEventSlim entered = new ManualResetEventSlim();
        using ManualResetEventSlim release = new ManualResetEventSlim();

        Task holder = Task.Run(() => db.Write(() =>
        {
            entered.Set();
            if (!release.Wait(TimeSpan.FromSeconds(10)))
            {
                throw new TimeoutException("The test did not release its write lock.");
            }
        }), TestContext.Current.CancellationToken);

        try
        {
            Assert.True(entered.Wait(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken));
            Task<int> execution = command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
            command.Cancel();
            release.Set();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await execution);
        }
        finally
        {
            release.Set();
            await holder;
        }

        Assert.Equal(0, db.Scalar("SELECT COUNT(*) FROM t"));
    }

    [Fact]
    public void ReaderBehaviors_AreHonored()
    {
        using Database db = new Database();
        db.Execute("CREATE TABLE t (a INT); INSERT INTO t VALUES (1), (2)");
        NetDbConnection connection = new NetDbConnection(db);
        connection.Open();
        using NetDbCommand command = new NetDbCommand("SELECT a FROM t ORDER BY a; SELECT 9", connection);

        using (NetDbDataReader single = command.ExecuteReader(CommandBehavior.SingleRow))
        {
            Assert.True(single.Read());
            Assert.False(single.Read());
            Assert.False(single.NextResult());
        }
        using (NetDbDataReader schema = command.ExecuteReader(CommandBehavior.SchemaOnly))
        {
            Assert.Equal((1, false), (schema.FieldCount, schema.HasRows));
        }

        Assert.Throws<NotSupportedException>(() => new NetDbCommand("DELETE FROM t", connection).ExecuteReader(CommandBehavior.SchemaOnly));

        using (command.ExecuteReader(CommandBehavior.CloseConnection))
        {
            Assert.Equal(ConnectionState.Open, connection.State);
        }

        Assert.Equal(ConnectionState.Closed, connection.State);
        Assert.Equal(2, db.Scalar("SELECT COUNT(*) FROM t"));
    }

    [Fact]
    public void TableDirect_ReadsAWholeTable()
    {
        using Database db = new Database();
        db.Execute("CREATE TABLE t (a INT); INSERT INTO t VALUES (5)");
        using NetDbConnection connection = new NetDbConnection(db);
        connection.Open();

        using NetDbCommand command = new NetDbCommand("t", connection) { CommandType = CommandType.TableDirect };

        Assert.Equal(5, command.ExecuteScalar());
        Assert.Throws<NotSupportedException>(() => command.CommandType = CommandType.StoredProcedure);
    }

    [Fact]
    public void TheFactory_AndTheAdapter_WorkThroughDbProviderFactories()
    {
        DbProviderFactories.RegisterFactory("NetDb", NetDbProviderFactory.Instance);
        DbProviderFactory factory = DbProviderFactories.GetFactory("NetDb");
        using Database db = new Database();
        db.Execute("CREATE TABLE t (a INT, b VARCHAR(5)); INSERT INTO t VALUES (1, 'x'), (2, 'y')");

        using NetDbConnection connection = new NetDbConnection(db);
        DbDataAdapter adapter = factory.CreateDataAdapter()!;
        adapter.SelectCommand = new NetDbCommand("SELECT * FROM t ORDER BY a", connection);
        DataSet set = new DataSet();
        adapter.Fill(set);

        Assert.Equal(["1 x", "2 y"], set.Tables[0].Rows.Cast<DataRow>().Select(r => string.Join(" ", r.ItemArray)));
        Assert.Equal(ConnectionState.Closed, connection.State);
        Assert.IsType<NetDbConnection>(factory.CreateConnection());
    }
}
