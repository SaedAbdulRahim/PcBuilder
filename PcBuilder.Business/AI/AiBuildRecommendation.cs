using PcBuilder.Entities.Enums;

namespace PcBuilder.Business.AI;

/// <summary>
/// Represents an AI-generated (or offline rule-based) PC system build recommendation from in-stock parts.
/// </summary>
public sealed class AiBuildRecommendation
{
    public IReadOnlyDictionary<PartCategory, int> SelectedPartIds { get; init; } =
        new Dictionary<PartCategory, int>();

    public string ExplanationTr { get; init; } = string.Empty;

    public decimal EstimatedTotalTl { get; init; }

    public bool IsOfflineFallback { get; init; }

    public string? StatusNoticeTr { get; init; }

    /// <summary>
    /// Sanitized diagnostic reason when offline fallback was triggered (never contains secrets).
    /// </summary>
    public string? FallbackDiagnostic { get; init; }
}
