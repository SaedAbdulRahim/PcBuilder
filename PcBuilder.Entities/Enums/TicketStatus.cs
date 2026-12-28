namespace PcBuilder.Entities.Enums;

/// <summary>
/// Represents the lifecycle states of a repair service ticket.
/// </summary>
public enum TicketStatus
{
    Received = 0,
    Diagnosing = 1,
    WaitingForPart = 2,
    Repairing = 3,
    Ready = 4,
    Delivered = 5,
    Cancelled = 6
}
