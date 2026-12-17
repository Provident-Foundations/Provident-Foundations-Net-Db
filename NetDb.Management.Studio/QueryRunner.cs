using System.Data;
using System.Data.Common;
using Provident.Foundations.NetDb;
using Provident.Foundations.NetDb.Data;

namespace NetDb.Management.Studio;

/// <summary>
/// Runs a script and materializes each result set for the UI thread.
/// </summary>
internal static class QueryRunner
{
    #region Public Methods / Functions
    /// <summary>
    /// Executes the specified SQL script against the database.
    /// </summary>
    /// <param name="database">The database used to execute the script.</param>
    /// <param name="sql">The SQL script to execute.</param>
    /// <returns>The result sets and affected-row count.</returns>
    public static async Task<QueryResult> RunAsync(Database database, string sql, CancellationToken cancellationToken)
    {
        using var connection = new NetDbConnection(database);
        connection.Open();
        using NetDbCommand command = connection.CreateCommand();
        command.CommandText = sql;
        using DbDataReader reader = await command.ExecuteReaderAsync(CommandBehavior.Default, cancellationToken).ConfigureAwait(false);
        var tables = new List<DataTable>();
        do
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (reader.FieldCount == 0)
            {
                continue;
            }
            var table = new DataTable();
            for (int index = 0; index < reader.FieldCount; index++)
            {
                string name = reader.GetName(index);
                if (string.IsNullOrEmpty(name))
                {
                    name = $"Column{index + 1}";
                }
                string uniqueName = name;
                for (int suffix = 2; table.Columns.Contains(uniqueName); suffix++)
                {
                    uniqueName = $"{name}{suffix}";
                }
                table.Columns.Add(uniqueName, reader.GetFieldType(index));
            }
            while (reader.Read())
            {
                cancellationToken.ThrowIfCancellationRequested();
                object[] values = new object[reader.FieldCount];
                reader.GetValues(values);
                table.Rows.Add(values);
            }
            tables.Add(table);
        }
        while (reader.NextResult());
        return new QueryResult(tables, reader.RecordsAffected);
    }
    #endregion
}

/// <summary>
/// Holds the materialized results and affected-row count of a script.
/// </summary>
/// <param name="Tables">The result sets.</param>
/// <param name="RecordsAffected">The number of affected rows.</param>
internal sealed record QueryResult(IReadOnlyList<DataTable> Tables, int RecordsAffected);
