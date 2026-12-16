using System.Data;

namespace NetDb.Management.Studio.TableDesigner;

/// <summary>
/// Writes the pieces of SQL that the table scripts share: quoted names, string literals and key rules.
/// </summary>
public static class SqlText
{
    #region Public Methods / Functions
    /// <summary>
    /// Quotes a name in brackets.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns>The quoted name.</returns>
    public static string Quote(string name) => "[" + name.Replace("]", "]]") + "]";

    /// <summary>
    /// Quotes and joins a list of names.
    /// </summary>
    /// <param name="names">The names.</param>
    /// <returns>The names, separated by commas.</returns>
    public static string Names(IEnumerable<string> names) => string.Join(", ", names.Select(Quote));

    /// <summary>
    /// Writes a string literal.
    /// </summary>
    /// <param name="value">The text.</param>
    /// <returns>The text in single quotes, with quotes doubled.</returns>
    public static string Text(string value) => "'" + value.Replace("'", "''") + "'";

    /// <summary>
    /// Writes the ON DELETE or ON UPDATE clause of a foreign key.
    /// </summary>
    /// <param name="action">DELETE or UPDATE.</param>
    /// <param name="rule">The rule.</param>
    /// <returns>The clause with a leading space, or an empty string for no action.</returns>
    public static string RuleText(string action, Rule rule) => rule switch
    {
        Rule.Cascade => $" ON {action} CASCADE",
        Rule.SetNull => $" ON {action} SET NULL",
        Rule.SetDefault => $" ON {action} SET DEFAULT",
        _ => string.Empty,
    };

    /// <summary>
    /// Writes a COMMENT ON statement.
    /// </summary>
    /// <param name="table">The table's name.</param>
    /// <param name="column">The column's name; null for the table.</param>
    /// <param name="text">The description; null or empty to remove it.</param>
    /// <returns>The statement, without a terminator.</returns>
    public static string Comment(string table, string? column, string? text)
    {
        string target = column is null ? $"TABLE {Quote(table)}" : $"COLUMN {Quote(table)}.{Quote(column)}";
        return $"COMMENT ON {target} IS {(string.IsNullOrEmpty(text) ? "NULL" : Text(text))}";
    }
    #endregion
}
