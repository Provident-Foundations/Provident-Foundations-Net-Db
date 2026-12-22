namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// Parses SQL type names and maps them to CLR-backed column types.
/// </summary>
/// <remarks>
/// Schema and expression parsers use this class for column definitions and conversions,
/// for example mapping <c>VARCHAR(50)</c> to a string type with a length limit.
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
            SyntaxConstants.Keywords.Long or SyntaxConstants.Keywords.Bigint or SyntaxConstants.Keywords.Int8 => typeof(long),
            SyntaxConstants.Keywords.Int or SyntaxConstants.Keywords.Integer or SyntaxConstants.Keywords.Int4 => typeof(int),
            SyntaxConstants.Keywords.Short or SyntaxConstants.Keywords.Smallint or SyntaxConstants.Keywords.Int2 => typeof(short),
            SyntaxConstants.Keywords.Byte or SyntaxConstants.Keywords.Tinyint => typeof(byte),
            SyntaxConstants.Keywords.Bool or SyntaxConstants.Keywords.Boolean or SyntaxConstants.Keywords.Bit => typeof(bool),
            SyntaxConstants.Keywords.Decimal or SyntaxConstants.Keywords.Numeric or SyntaxConstants.Keywords.Money => typeof(decimal),
            SyntaxConstants.Keywords.Float or SyntaxConstants.Keywords.Real or SyntaxConstants.Keywords.Float4 => typeof(float),
            SyntaxConstants.Keywords.Double or SyntaxConstants.Keywords.DoublePrecision or SyntaxConstants.Keywords.Float8 => typeof(double),
            SyntaxConstants.Keywords.Datetime or SyntaxConstants.Keywords.Datetime2 or SyntaxConstants.Keywords.Smalldatetime or SyntaxConstants.Keywords.Timestamp or SyntaxConstants.Keywords.Timestamptz => typeof(DateTime),
            SyntaxConstants.Keywords.Date => typeof(DateOnly),
            SyntaxConstants.Keywords.Time => typeof(Provident.Foundations.Common.Time),
            SyntaxConstants.Keywords.String or SyntaxConstants.Keywords.Varchar or SyntaxConstants.Keywords.Nvarchar or SyntaxConstants.Keywords.Char or SyntaxConstants.Keywords.Nchar or SyntaxConstants.Keywords.Text or SyntaxConstants.Keywords.Ntext
                or SyntaxConstants.Keywords.Character or SyntaxConstants.Keywords.CharacterVarying => typeof(string),
            SyntaxConstants.Keywords.Guid or SyntaxConstants.Keywords.Uniqueidentifier or SyntaxConstants.Keywords.Uuid => typeof(Guid),
            _ => throw sql.Error(string.Format(SyntaxConstants.Diagnostics.UnsupportedColumnType0, name)),
        };
        int maxLength = type == typeof(string) && args.Count > 0 && !args[0].Equals(SyntaxConstants.Keywords.Max, StringComparison.OrdinalIgnoreCase)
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
        if ((name == SyntaxConstants.Keywords.Character && sql.Accept(SyntaxConstants.Keywords.Varying)) || (name == SyntaxConstants.Keywords.Double && sql.Accept(SyntaxConstants.Keywords.Precision)))
        {
            name += name == SyntaxConstants.Keywords.Character ? SyntaxConstants.Tokens.VaryingSuffix : SyntaxConstants.Tokens.PrecisionSuffix;
        }

        List<string> args = sql.ReadArgs();
        if (name == SyntaxConstants.Keywords.Time && args.Count > 0 && (args.Count != 1 || args[0] != SyntaxConstants.Tokens.Value0))
        {
            throw sql.Error(SyntaxConstants.Diagnostics.TimeSupportsOnlyWholeSecondPrecisionTimeOrTime0);
        }

        bool withTimeZone = sql.Accept(SyntaxConstants.Keywords.With, SyntaxConstants.Keywords.Time, SyntaxConstants.Keywords.Zone);
        if (name == SyntaxConstants.Keywords.Time && withTimeZone)
        {
            throw sql.Error(SyntaxConstants.Diagnostics.TimeWithTimeZoneIsNotSupported);
        }

        if (!withTimeZone)
        {
            sql.Accept(SyntaxConstants.Keywords.Without, SyntaxConstants.Keywords.Time, SyntaxConstants.Keywords.Zone);
        }

        return (name, args);
    }
}
