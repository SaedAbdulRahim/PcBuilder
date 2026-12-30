using PcBuilder.Business.Common;
using PcBuilder.Entities.Enums;

namespace PcBuilder.Business.Services;

/// <summary>
/// Defines the deterministic repair ticket state machine and Turkish status labels.
/// </summary>
public static class TicketStatusWorkflow
{
    private static readonly Dictionary<TicketStatus, string> TurkishLabels = new()
    {
        [TicketStatus.Received] = "Teslim Alındı",
        [TicketStatus.Diagnosing] = "Arıza Tespiti Yapılıyor",
        [TicketStatus.WaitingForPart] = "Parça Bekleniyor",
        [TicketStatus.Repairing] = "Onarımda",
        [TicketStatus.Ready] = "Teslime Hazır",
        [TicketStatus.Delivered] = "Teslim Edildi",
        [TicketStatus.Cancelled] = "İptal Edildi"
    };

    private static readonly Dictionary<TicketStatus, TicketStatus[]> AllowedNextStates = new()
    {
        [TicketStatus.Received] = new[] { TicketStatus.Diagnosing, TicketStatus.Cancelled },
        [TicketStatus.Diagnosing] = new[] { TicketStatus.WaitingForPart, TicketStatus.Repairing, TicketStatus.Cancelled },
        [TicketStatus.WaitingForPart] = new[] { TicketStatus.Repairing, TicketStatus.Diagnosing, TicketStatus.Cancelled },
        [TicketStatus.Repairing] = new[] { TicketStatus.WaitingForPart, TicketStatus.Ready, TicketStatus.Cancelled },
        [TicketStatus.Ready] = new[] { TicketStatus.Delivered, TicketStatus.Repairing, TicketStatus.Cancelled },
        [TicketStatus.Delivered] = Array.Empty<TicketStatus>(),
        [TicketStatus.Cancelled] = Array.Empty<TicketStatus>()
    };

    public static IReadOnlyDictionary<TicketStatus, string> StatusLabels => TurkishLabels;

    public static string GetStatusLabel(TicketStatus status) =>
        TurkishLabels.TryGetValue(status, out var label) ? label : status.ToString();

    public static IReadOnlyList<TicketStatus> GetAllowedTransitions(TicketStatus currentStatus) =>
        AllowedNextStates.TryGetValue(currentStatus, out var next) ? next : Array.Empty<TicketStatus>();

    public static bool IsTerminal(TicketStatus status) =>
        status is TicketStatus.Delivered or TicketStatus.Cancelled;

    public static bool CanTransition(TicketStatus currentStatus, TicketStatus newStatus)
    {
        if (currentStatus == newStatus)
        {
            return false;
        }

        return AllowedNextStates.TryGetValue(currentStatus, out var allowed) &&
               allowed.Contains(newStatus);
    }

    public static ServiceResult ValidateTransition(TicketStatus currentStatus, TicketStatus newStatus)
    {
        var currentLabel = GetStatusLabel(currentStatus);
        var nextLabel = GetStatusLabel(newStatus);

        if (currentStatus == newStatus)
        {
            return ServiceResult.Fail($"Servis kaydı zaten '{currentLabel}' durumunda.");
        }

        if (IsTerminal(currentStatus))
        {
            return ServiceResult.Fail(
                $"'{currentLabel}' durumundaki kapanmış bir servis kaydı yeniden açılamaz veya durumu değiştirilemez.");
        }

        if (!CanTransition(currentStatus, newStatus))
        {
            var allowedText = string.Join(", ", GetAllowedTransitions(currentStatus).Select(GetStatusLabel));
            return ServiceResult.Fail(
                $"'{currentLabel}' durumundan doğrudan '{nextLabel}' durumuna geçiş yapılamaz. İzin verilen durumlar: {allowedText}.");
        }

        return ServiceResult.Ok();
    }
}
