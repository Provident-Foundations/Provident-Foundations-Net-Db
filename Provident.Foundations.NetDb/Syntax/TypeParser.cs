namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// Parses SQL type names and maps them to CLR types.
/// </summary>
/// <remarks>
/// <code>
/// type := word [ VARYING | PRECISION ] [ ( n [, m] ) ] [ WITH | WITHOUT TIME ZONE ]
/// </code>
/// The C#-style names (LONG, SHORT, STRING, BOOL, FLOAT, ...) follow C# meanings, so FLOAT is
/// <see cref="float"/>; common SQL Server and PostgreSQL spellings are accepted alongside them.
/// Precision and scale are read and dropped; a text type's length becomes its limit.
/// </remarks>
internal static class TypeParser
{
    /// <summary>
    /// Parses a type and maps it to a CLR type.
    /// </summary>
    /// <param name="sql">The script, positioned at the type.</param>
    /// <returns>
    /// The type.
    /// </returns>
    /// <exception cref="FormatException">
    /// The type is not supported or its length is not a number.
    /// </exception>
    public static ColumnType Parse(SqlTokenReader sql)
    {
        (string name, List<string> args) = Read(sql);
        Type type = name switch
        {
            "LONG" or "BIGINT" or "INT8" => typeof(long),
            "INT" or "INTEGER" or "INT4" => typeof(int),
            "SHORT" or "SMALLINT" or "INT2" => typeof(short),
            "BYTE" or "TINYINT" => typeof(byte),
            "BOOL" or "BOOLEAN" or "BIT" => typeof(bool),
            "DECIMAL" or "NUMERIC" or "MONEY" => typeof(decimal),
            "FLOAT" or "REAL" or "FLOAT4" => typeof(float),
            "DOUBLE" or "DOUBLE PRECISION" or "FLOAT8" => typeof(double),
            "DATETIME" or "DATETIME2" or "SMALLDATETIME" or "TIMESTAMP" or "TIMESTAMPTZ" => typeof(DateTime),
            "DATE" => typeof(DateOnly),
            "TIME" => typeof(Provident.Foundations.Common.Time),
            "STRING" or "VARCHAR" or "NVARCHAR" or "CHAR" or "NCHAR" or "TEXT" or "NTEXT"
                or "CHARACTER" or "CHARACTER VARYING" => typeof(string),
            "GUID" or "UNIQUEIDENTIFIER" or "UUID" => typeof(Guid),
            _ => throw sql.Error($"Unsupported column type '{name}'."),
        };
        int maxLength = type == typeof(string) && args.Count > 0 && !args[0].Equals("MAX", StringComparison.OrdinalIgnoreCase)
            ? (int)sql.ReadInteger(args[0])
            : -1;
        return new ColumnType(type, maxLength);
    }

    /// <summary>
    /// Reads a type and drops it, as after a PostgreSQL <c>::</c> cast in a default.
    /// </summary>
    /// <param name="sql">The script, positioned at the type.</param>
    /// <exception cref="FormatException">
    /// The statement ends, or the argument list is not closed.
    /// </exception>
    public static void Skip(SqlTokenReader sql) => Read(sql);

    /// <summary>
    /// Reads a type as written: its name, an optional argument list and an optional time-zone suffix.
    /// </summary>
    /// <remarks>
    /// The two-word names CHARACTER VARYING and DOUBLE PRECISION come back as one name with a
    /// single space. Time-zone suffixes are read and dropped except that TIME WITH TIME ZONE is rejected.
    /// </remarks>
    /// <param name="sql">The script, positioned at the type.</param>
    /// <returns>
    /// The upper-case type name and its arguments (empty when there are none).
    /// </returns>
    private static (string Name, List<string> Args) Read(SqlTokenReader sql)
    {
        string name = sql.Next().ToUpperInvariant();
        if ((name == "CHARACTER" && sql.Accept("VARYING")) || (name == "DOUBLE" && sql.Accept("PRECISION")))
        {
            name += name == "CHARACTER" ? " VARYING" : " PRECISION";
        }

        List<string> args = sql.ReadArgs();
        if (name == "TIME" && args.Count > 0 && (args.Count != 1 || args[0] != "0"))
        {
            throw sql.Error("TIME supports only whole-second precision (TIME or TIME(0)).");
        }

        bool withTimeZone = sql.Accept("WITH", "TIME", "ZONE");
        if (name == "TIME" && withTimeZone)
        {
            throw sql.Error("TIME WITH TIME ZONE is not supported.");
        }

        if (!withTimeZone)
        {
            sql.Accept("WITHOUT", "TIME", "ZONE");
        }

        return (name, args);
    }
}
