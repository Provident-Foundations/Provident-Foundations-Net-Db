using System.Data;
using System.Globalization;
using System.Text;
using Provident.Foundations.Common;
using Provident.Foundations.NetDb;

namespace NetDb.Management.Studio;

/// <summary>
/// Generates the SQL that recreates an existing table.
/// </summary>
public static class TableScriptGenerator
{
    #region Public Methods / Functions
    /// <summary>
    /// Generates the CREATE TABLE statement for a table, followed by CREATE INDEX statements for its plain indexes.
    /// </summary>
    /// <param name="database">The database that holds the table.</param>
    /// <param name="tableName">The name of the table.</param>
    /// <returns>The SQL script.</returns>
    /// <exception cref="InvalidOperationException">The table does not exist.</exception>
    /// <exception cref="NotSupportedException">A column has a type that SQL cannot declare.</exception>
    public static string Generate(Database database, string tableName) => database.Read(() =>
    {
        DataTable table = database.Table(tableName);
        var lines = new List<string>();
        foreach (DataColumn column in table.Columns)
        {
            lines.Add("    " + ColumnDefinition(column));
        }

        var foreignParents = new List<string>();
        foreach (Constraint constraint in table.Constraints)
        {
            if (constraint is UniqueConstraint unique)
            {
                string kind = unique.IsPrimaryKey ? "PRIMARY KEY" : "UNIQUE";
                lines.Add($"    CONSTRAINT {Quote(unique.ConstraintName)} {kind} ({Names(unique.Columns.Select(c => c.ColumnName))})");
            }
            else if (constraint is ForeignKeyConstraint foreign)
            {
                string line = $"    CONSTRAINT {Quote(foreign.ConstraintName)} FOREIGN KEY ({Names(foreign.Columns.Select(c => c.ColumnName))})" +
                    $" REFERENCES {Quote(foreign.RelatedTable.TableName)} ({Names(foreign.RelatedColumns.Select(c => c.ColumnName))})" +
                    RuleText("DELETE", foreign.DeleteRule) + RuleText("UPDATE", foreign.UpdateRule);
                lines.Add(line);
                if (!string.Equals(foreign.RelatedTable.TableName, table.TableName, StringComparison.OrdinalIgnoreCase))
                {
                    foreignParents.Add(foreign.RelatedTable.TableName);
                }
            }
        }

        var script = new StringBuilder();
        if (foreignParents.Count > 0)
        {
            script.Append("-- Requires these tables to exist first: ").AppendLine(string.Join(", ", foreignParents.Distinct(StringComparer.OrdinalIgnoreCase)));
        }

        script.AppendLine($"CREATE TABLE {Quote(table.TableName)} (");
        script.AppendLine(string.Join(",\r\n", lines));
        script.AppendLine(");");
        foreach ((string name, string[] columns) in database.GetIndexes(tableName))
        {
            script.AppendLine();
            script.AppendLine($"CREATE INDEX {Quote(name)} ON {Quote(table.TableName)} ({Names(columns)});");
        }

        var comments = new List<string>();
        string? tableDescription = database.GetDescription(table.TableName);
        if (!string.IsNullOrEmpty(tableDescription))
        {
            comments.Add(TableDesigner.SqlText.Comment(table.TableName, null, tableDescription) + ";");
        }

        foreach (DataColumn column in table.Columns)
        {
            string? description = database.GetDescription(table.TableName, column.ColumnName);
            if (!string.IsNullOrEmpty(description))
            {
                comments.Add(TableDesigner.SqlText.Comment(table.TableName, column.ColumnName, description) + ";");
            }
        }

        if (comments.Count > 0)
        {
            script.AppendLine();
            foreach (string comment in comments)
            {
                script.AppendLine(comment);
            }
        }

        return script.ToString();
    });
    #endregion

    #region Private Methods / Functions
    private static string ColumnDefinition(DataColumn column)
    {
        StringBuilder text = new StringBuilder(Quote(column.ColumnName)).Append(' ').Append(TypeName(column));
        if (column.AutoIncrement)
        {
            text.Append(string.Create(CultureInfo.InvariantCulture, $" IDENTITY({column.AutoIncrementSeed}, {column.AutoIncrementStep})"));
        }

        text.Append(column.AllowDBNull ? " NULL" : " NOT NULL");
        if (column.DefaultValue is not DBNull && column.DefaultValue is not null)
        {
            text.Append(" DEFAULT ").Append(Literal(column.DefaultValue));
        }

        return text.ToString();
    }

    private static string TypeName(DataColumn column)
    {
        Type type = column.DataType;
        if (type == typeof(string))
        {
            return column.MaxLength >= 0 ? $"VARCHAR({column.MaxLength.ToString(CultureInfo.InvariantCulture)})" : "VARCHAR(MAX)";
        }

        return type switch
        {
            _ when type == typeof(long) => "BIGINT",
            _ when type == typeof(int) => "INT",
            _ when type == typeof(short) => "SMALLINT",
            _ when type == typeof(byte) => "TINYINT",
            _ when type == typeof(bool) => "BIT",
            _ when type == typeof(decimal) => "DECIMAL",
            _ when type == typeof(float) => "REAL",
            _ when type == typeof(double) => "DOUBLE PRECISION",
            _ when type == typeof(DateTime) => "DATETIME",
            _ when type == typeof(DateOnly) => "DATE",
            _ when type == typeof(Time) => "TIME",
            _ when type == typeof(Guid) => "UNIQUEIDENTIFIER",
            _ => throw new NotSupportedException($"Column '{column.ColumnName}' has type {type.Name}, which has no SQL type name."),
        };
    }

    private static string Literal(object value) => value switch
    {
        bool b => b ? "1" : "0",
        DateOnly d => Text(d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
        DateTime d => Text(d.ToString("yyyy-MM-dd HH:mm:ss.FFFFFFF", CultureInfo.InvariantCulture)),
        Time t => Text(string.Create(CultureInfo.InvariantCulture, $"{t.Hour:D2}:{t.Minute:D2}:{t.Second:D2}")),
        string s => Text(s),
        IFormattable f when value.GetType().IsPrimitive || value is decimal => f.ToString(null, CultureInfo.InvariantCulture),
        _ => Text(Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty),
    };

    private static string RuleText(string action, Rule rule) => rule switch
    {
        Rule.Cascade => $" ON {action} CASCADE",
        Rule.SetNull => $" ON {action} SET NULL",
        Rule.SetDefault => $" ON {action} SET DEFAULT",
        _ => string.Empty,
    };

    private static string Text(string value) => "'" + value.Replace("'", "''") + "'";

    private static string Quote(string name) => "[" + name.Replace("]", "]]") + "]";

    private static string Names(IEnumerable<string> names) => string.Join(", ", names.Select(Quote));
    #endregion
}
