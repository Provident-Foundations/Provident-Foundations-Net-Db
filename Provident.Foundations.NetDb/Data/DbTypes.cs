using System.Data;
using Provident.Foundations.Common;

namespace Provident.Foundations.NetDb.Data;

/// <summary>
/// Maps between <see cref="DbType"/>s and the CLR types NetDb stores.
/// </summary>
internal static class DbTypes
{
    /// <summary>
    /// Infers a parameter's <see cref="DbType"/> from its value, as other providers do.
    /// </summary>
    /// <param name="value">The value; null or <see cref="DBNull"/> for NULL.</param>
    /// <returns>
    /// The type: <see cref="DbType.String"/> for NULL, <see cref="DbType.Object"/> for a value of no
    /// other type.
    /// </returns>
    public static DbType Of(object? value) => value switch
    {
        null or DBNull => DbType.String,
        Guid => DbType.Guid,
        byte[] => DbType.Binary,
        DateOnly => DbType.Date,
        DateTimeOffset => DbType.DateTimeOffset,
        Time or TimeSpan or TimeOnly => DbType.Time,
        _ => Type.GetTypeCode(value.GetType()) switch
        {
            TypeCode.Boolean => DbType.Boolean,
            TypeCode.Byte => DbType.Byte,
            TypeCode.SByte => DbType.SByte,
            TypeCode.Int16 => DbType.Int16,
            TypeCode.UInt16 => DbType.UInt16,
            TypeCode.Int32 => DbType.Int32,
            TypeCode.UInt32 => DbType.UInt32,
            TypeCode.Int64 => DbType.Int64,
            TypeCode.UInt64 => DbType.UInt64,
            TypeCode.Single => DbType.Single,
            TypeCode.Double => DbType.Double,
            TypeCode.Decimal => DbType.Decimal,
            TypeCode.DateTime => DbType.DateTime,
            TypeCode.Char => DbType.StringFixedLength,
            TypeCode.String => DbType.String,
            _ => DbType.Object,
        },
    };

    /// <summary>
    /// Finds the CLR type NetDb stores a <see cref="DbType"/> as.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <returns>
    /// The CLR type, or null when values of that type are passed on as they are.
    /// </returns>
    public static Type? ClrType(DbType type) => type switch
    {
        DbType.String or DbType.AnsiString or DbType.StringFixedLength or DbType.AnsiStringFixedLength or DbType.Xml => typeof(string),
        DbType.Boolean => typeof(bool),
        DbType.Byte => typeof(byte),
        DbType.Int16 => typeof(short),
        DbType.Int32 => typeof(int),
        DbType.Int64 => typeof(long),
        DbType.Decimal or DbType.Currency or DbType.VarNumeric => typeof(decimal),
        DbType.Single => typeof(float),
        DbType.Double => typeof(double),
        DbType.DateTime or DbType.DateTime2 => typeof(DateTime),
        DbType.Date => typeof(DateOnly),
        DbType.Time => typeof(Time),
        DbType.Guid => typeof(Guid),
        _ => null,
    };
}
