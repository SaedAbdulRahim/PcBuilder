namespace PcBuilder.Business.Compatibility;

/// <summary>
/// Represents a single hardware compatibility finding with a Turkish user-facing explanation.
/// </summary>
public sealed record CompatibilityIssue(
    string RuleName,
    CompatibilitySeverity Severity,
    string Message);
