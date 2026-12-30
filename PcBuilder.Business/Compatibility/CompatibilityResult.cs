namespace PcBuilder.Business.Compatibility;

/// <summary>
/// Aggregated result produced by evaluating all registered <see cref="ICompatibilityRule"/> strategies.
/// </summary>
public class CompatibilityResult
{
    public CompatibilityResult(IEnumerable<CompatibilityIssue>? issues = null)
    {
        Issues = issues is null
            ? Array.Empty<CompatibilityIssue>()
            : issues.ToArray();
    }

    public IReadOnlyList<CompatibilityIssue> Issues { get; }

    /// <summary>
    /// True when there are no blocking errors (warnings may still be present).
    /// </summary>
    public bool IsCompatible => Issues.All(issue => issue.Severity != CompatibilitySeverity.Error);

    public bool HasWarnings => Issues.Any(issue => issue.Severity == CompatibilitySeverity.Warning);

    public IEnumerable<CompatibilityIssue> Errors =>
        Issues.Where(issue => issue.Severity == CompatibilitySeverity.Error);

    public IEnumerable<CompatibilityIssue> Warnings =>
        Issues.Where(issue => issue.Severity == CompatibilitySeverity.Warning);
}
