namespace NetDb.Management.Studio.TableDesigner;

/// <summary>
/// How serious a <see cref="DesignIssue"/> is.
/// </summary>
public enum IssueSeverity
{
    /// <summary>
    /// The design cannot be saved until the issue is fixed.
    /// </summary>
    Error,

    /// <summary>
    /// The design can be saved, but may not do what the user expects.
    /// </summary>
    Warning,
}

/// <summary>
/// A problem found in a table design.
/// </summary>
/// <param name="Severity">How serious the problem is.</param>
/// <param name="Target">The <see cref="TableDesign"/>, <see cref="ColumnDesign"/>, <see cref="IndexDesign"/> or <see cref="ForeignKeyDesign"/> that has the problem.</param>
/// <param name="Property">The name of the property that has the problem, such as <c>Name</c> or <c>Default</c>; null for the target as a whole.</param>
/// <param name="Message">What is wrong, in a sentence a user can act on.</param>
public sealed record DesignIssue(IssueSeverity Severity, object Target, string? Property, string Message);
