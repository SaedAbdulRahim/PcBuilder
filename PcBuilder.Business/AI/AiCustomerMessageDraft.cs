namespace PcBuilder.Business.AI;

/// <summary>
/// Represents a polite Turkish customer SMS / WhatsApp notification draft generated for a repair ticket.
/// </summary>
public sealed class AiCustomerMessageDraft
{
    public string MessageTr { get; init; } = string.Empty;

    public bool IsOfflineFallback { get; init; }

    public string? StatusNoticeTr { get; init; }

    /// <summary>
    /// Sanitized diagnostic reason when offline fallback was triggered (never contains secrets).
    /// </summary>
    public string? FallbackDiagnostic { get; init; }
}
