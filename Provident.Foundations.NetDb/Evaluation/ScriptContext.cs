namespace Provident.Foundations.NetDb.Evaluation;

/// <summary>
/// What a script's compiled expressions read while they run, beyond the rows they are given.
/// </summary>
/// <remarks>
/// One context serves one script on one thread.
/// </remarks>
/// <param name="parameters">The values of the script's parameters, by name without its @, : or $, ignoring case.</param>
internal sealed class ScriptContext(IReadOnlyDictionary<string, object?> parameters)
{
    /// <summary>
    /// The values of the script's parameters, by name without its @, : or $, ignoring case.
    /// </summary>
    public IReadOnlyDictionary<string, object?> Parameters { get; } = parameters;

    /// <summary>
    /// The row's values before the UPDATE or DELETE now running changes it, which DELETED.column
    /// reads; null at other times.
    /// </summary>
    public object?[]? Before
    {
        get; set;
    }

    /// <summary>
    /// The identity of the row most recently inserted by this script, or null; SCOPE_IDENTITY() reads it.
    /// </summary>
    public object? LastIdentity
    {
        get; set;
    }
}
