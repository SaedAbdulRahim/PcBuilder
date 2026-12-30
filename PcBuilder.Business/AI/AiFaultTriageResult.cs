namespace PcBuilder.Business.AI;

/// <summary>
/// Represents an AI-generated (or offline rule-based) technical service fault triage and diagnostic checklist.
/// </summary>
public sealed class AiFaultTriageResult
{
    public IReadOnlyList<string> ProbableCausesTr { get; init; } = Array.Empty<string>();

    public IReadOnlyList<string> DiagnosticStepsTr { get; init; } = Array.Empty<string>();

    public IReadOnlyList<string> RecommendedPartsToCheckTr { get; init; } = Array.Empty<string>();

    public string SummaryTr { get; init; } = string.Empty;

    public bool IsOfflineFallback { get; init; }

    public string? StatusNoticeTr { get; init; }

    /// <summary>
    /// Sanitized diagnostic reason when offline fallback was triggered (never contains secrets).
    /// </summary>
    public string? FallbackDiagnostic { get; init; }
}
