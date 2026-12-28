using PcBuilder.Entities.Common;
using PcBuilder.Entities.Enums;

namespace PcBuilder.Entities.Entities;

/// <summary>
/// Audit trail entry recording a status transition on a repair ticket.
/// </summary>
public class TicketStatusLog : BaseEntity
{
    private string? _note;

    public TicketStatusLog()
    {
    }

    public TicketStatusLog(
        int repairTicketId,
        TicketStatus oldStatus,
        TicketStatus newStatus,
        string? note = null,
        DateTime? changedAt = null)
    {
        RepairTicketId = repairTicketId;
        OldStatus = oldStatus;
        NewStatus = newStatus;
        Note = note;
        ChangedAt = changedAt ?? DateTime.UtcNow;
    }

    public int RepairTicketId { get; set; }

    public RepairTicket RepairTicket { get; set; } = null!;

    public TicketStatus OldStatus { get; set; }

    public TicketStatus NewStatus { get; set; }

    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;

    public string? Note
    {
        get => _note;
        set => _note = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
