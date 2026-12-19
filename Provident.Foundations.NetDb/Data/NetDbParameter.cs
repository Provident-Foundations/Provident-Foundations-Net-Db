using System.Data;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;
using Provident.Foundations.NetDb.Evaluation;

namespace Provident.Foundations.NetDb.Data;

/// <summary>
/// A value for a <c>@name</c> (or <c>:name</c>, <c>$name</c>) parameter of a command.
/// </summary>
/// <remarks>
/// Only input parameters are supported. When <see cref="DbType"/> is set, the value is converted to
/// the type NetDb stores for it before the command runs, so <c>"5"</c> sent as
/// <see cref="DbType.Int32"/> arrives as 5; otherwise the value is passed on as it is.
/// <see cref="Size"/>, <see cref="DbParameter.Precision"/> and <see cref="DbParameter.Scale"/> are
/// kept for callers but do not change the value. An explicitly set <see cref="DbType.Date"/> converts
/// date strings and <see cref="DateTime"/> values to <see cref="DateOnly"/>, discarding the time.
/// An explicitly set <see cref="DbType.Time"/> converts
/// time strings, <see cref="TimeSpan"/>, <see cref="TimeOnly"/> and <see cref="DateTime"/> to
/// <see cref="Provident.Foundations.Common.Time"/> when they are within a day and have whole-second precision.
/// </remarks>
public sealed class NetDbParameter : DbParameter
{
    private DbType? _dbType;
    private string _parameterName = "";
    private string _sourceColumn = "";

    /// <summary>
    /// Makes a parameter with no name and a NULL value.
    /// </summary>
    public NetDbParameter()
    {
    }

    /// <summary>
    /// Makes a parameter.
    /// </summary>
    /// <param name="parameterName">The name, with or without its @.</param>
    /// <param name="value">The value; null or <see cref="DBNull"/> for NULL.</param>
    public NetDbParameter(string? parameterName, object? value)
    {
        ParameterName = parameterName;
        Value = value;
    }

    /// <summary>
    /// The value's type: as set, or else inferred from <see cref="Value"/>.
    /// </summary>
    public override DbType DbType
    {
        get => _dbType ?? DbTypes.Of(Value);
        set => _dbType = value;
    }

    /// <summary>
    /// The direction, which must stay <see cref="ParameterDirection.Input"/> for the command to run.
    /// </summary>
    public override ParameterDirection Direction { get; set; } = ParameterDirection.Input;

    /// <inheritdoc/>
    public override bool IsNullable
    {
        get; set;
    }

    /// <summary>
    /// The name, with or without its @, : or $; names ignore case.
    /// </summary>
    [AllowNull]
    public override string ParameterName
    {
        get => _parameterName;
        set => _parameterName = value ?? "";
    }

    /// <summary>
    /// The largest size of the value, kept for callers; NetDb does not cut values to it.
    /// </summary>
    public override int Size
    {
        get; set;
    }

    /// <summary>
    /// The column of a <see cref="DataTable"/> a data adapter takes the value from.
    /// </summary>
    [AllowNull]
    public override string SourceColumn
    {
        get => _sourceColumn;
        set => _sourceColumn = value ?? "";
    }

    /// <inheritdoc/>
    public override bool SourceColumnNullMapping
    {
        get; set;
    }

    /// <summary>
    /// The value; null or <see cref="DBNull"/> for NULL.
    /// </summary>
    public override object? Value
    {
        get; set;
    }

    /// <summary>
    /// Forgets a <see cref="DbType"/> that was set, so it is inferred from the value again.
    /// </summary>
    public override void ResetDbType() => _dbType = null;

    /// <summary>
    /// Gets the value a query sees.
    /// </summary>
    /// <returns>
    /// Null for NULL; otherwise the value, converted to the CLR type of a <see cref="DbType"/> that was set.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The value does not convert to its <see cref="DbType"/>.
    /// </exception>
    internal object? QueryValue()
    {
        if (Value is null or DBNull)
        {
            return null;
        }

        if (_dbType is not { } type || DbTypes.ClrType(type) is not { } clr || Value.GetType() == clr)
        {
            return Value;
        }

        try
        {
            return SqlValues.To(Value, clr);
        }
        catch (InvalidOperationException e)
        {
            throw new InvalidOperationException($"Parameter {ParameterName}: {e.Message}", e.InnerException);
        }
    }
}
