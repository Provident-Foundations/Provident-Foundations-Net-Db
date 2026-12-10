using System.Data;
using Provident.Foundations.NetDb;
using Provident.Foundations.NetDb.Data;

namespace NetDb.Management.Studio;

/// <summary>Runs a script once and materializes each result set for the UI thread.</summary>
internal static class QueryRunner
{
    public static QueryResult Run(Database database, string sql)
    {
        using var connection = new NetDbConnection(database);
        connection.Open();
        using NetDbCommand command = connection.CreateCommand();
        command.CommandText = sql;
        using NetDbDataReader reader = command.ExecuteReader();
        var tables = new List<DataTable>();
        do
        {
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
                object[] values = new object[reader.FieldCount];
                reader.GetValues(values);
                table.Rows.Add(values);
            }
            tables.Add(table);
        }
        while (reader.NextResult());
        return new QueryResult(tables, reader.RecordsAffected);
    }
}

/// <summary>Holds the materialized results and affected-row count of a script.</summary>
internal sealed record QueryResult(IReadOnlyList<DataTable> Tables, int RecordsAffected);
