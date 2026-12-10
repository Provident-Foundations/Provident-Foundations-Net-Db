namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// The operators that take two operands.
/// </summary>
internal enum BinaryOperator
{
    /// <summary>
    /// OR, three-valued.
    /// </summary>
    Or,

    /// <summary>
    /// AND, three-valued.
    /// </summary>
    And,

    /// <summary>
    /// =
    /// </summary>
    Equal,

    /// <summary>
    /// &lt;&gt; or !=
    /// </summary>
    NotEqual,

    /// <summary>
    /// &lt;
    /// </summary>
    Less,

    /// <summary>
    /// &lt;=
    /// </summary>
    LessOrEqual,

    /// <summary>
    /// &gt;
    /// </summary>
    Greater,

    /// <summary>
    /// &gt;=
    /// </summary>
    GreaterOrEqual,

    /// <summary>
    /// +, which also joins two strings.
    /// </summary>
    Add,

    /// <summary>
    /// -
    /// </summary>
    Subtract,

    /// <summary>
    /// *
    /// </summary>
    Multiply,

    /// <summary>
    /// /, which truncates between integers.
    /// </summary>
    Divide,

    /// <summary>
    /// %
    /// </summary>
    Modulo,

    /// <summary>
    /// ||, which joins any two values as text.
    /// </summary>
    Concatenate,
}
