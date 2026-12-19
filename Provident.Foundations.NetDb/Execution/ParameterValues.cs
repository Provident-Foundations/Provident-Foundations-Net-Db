using System.Collections;
using System.Globalization;
using System.Reflection;

namespace Provident.Foundations.NetDb.Execution;

/// <summary>
/// Gathers a script's parameter values from what the caller hands over.
/// </summary>
internal static class ParameterValues
{
    /// <summary>
    /// Gathers parameter values from a dictionary or from an object's properties.
    /// </summary>
    /// <param name="parameters">
    /// A dictionary keyed by name, an object whose properties are named for the parameters, or null.
    /// </param>
    /// <returns>
    /// The values by name, without @, : or $, ignoring case: null for NULL, enums as their numbers,
    /// characters as text.
    /// </returns>
    public static Dictionary<string, object?> From(object? parameters)
    {
        IEnumerable<(string Name, object? Value)> pairs = parameters switch
        {
            null => [],
            IEnumerable<KeyValuePair<string, object?>> pairList => pairList.Select(pair => (pair.Key, pair.Value)),
            IDictionary dictionary => dictionary.Keys.Cast<object>().Select(key => (key.ToString()!, dictionary[key])),
            _ => parameters.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(property => property.GetIndexParameters().Length == 0)
                .Select(property => (property.Name, property.GetValue(parameters))),
        };
        Dictionary<string, object?> values = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        foreach ((string name, object? value) in pairs)
        {
            values[name.TrimStart('@', ':', '$')] = value switch
            {
                null or DBNull => null,
                Enum e => Convert.ChangeType(e, e.GetTypeCode(), CultureInfo.InvariantCulture),
                char c => c.ToString(),
                _ => value,
            };
        }

        return values;
    }
}
