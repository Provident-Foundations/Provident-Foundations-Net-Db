namespace Provident.Foundations.NetDb.Syntax;

/// <summary>
/// A parameter, whose value the caller supplies when the script runs.
/// </summary>
/// <param name="Line">The line on which it is written.</param>
/// <param name="Name">The name as written, with its leading @, : or $.</param>
internal sealed record Parameter(int Line, string Name) : SqlExpression(Line)
{
    /// <inheritdoc/>
    public override T Accept<T>(IExpressionVisitor<T> visitor) => visitor.Visit(this);
}
