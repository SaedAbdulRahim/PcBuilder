using PcBuilder.Entities.Common;
using PcBuilder.Entities.Enums;

namespace PcBuilder.Entities.Entities;

/// <summary>
/// Represents a technical service repair ticket tracked through defined workflow states.
/// </summary>
public class RepairTicket : BaseEntity
{
    private string _faultDescription = string.Empty;
    private string? _diagnosisNotes;
    private decimal _estimatedCost;
    private decimal? _finalCost;

    public RepairTicket()
    {
    }

    public RepairTicket(int deviceId, string faultDescription, decimal estimatedCost = 0m, int? technicianId = null)
    {
        DeviceId = deviceId;
        TechnicianId = technicianId;
        FaultDescription = faultDescription;
        EstimatedCost = estimatedCost;
        Status = TicketStatus.Received;
    }

    public int DeviceId { get; set; }

    public Device Device { get; set; } = null!;

    public int? TechnicianId { get; set; }

    public Technician? Technician { get; set; }

    public string FaultDescription
    {
        get => _faultDescription;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("Fault description cannot be empty.", nameof(FaultDescription));
            }

            _faultDescription = value.Trim();
        }
    }

    public string? DiagnosisNotes
    {
        get => _diagnosisNotes;
        set => _diagnosisNotes = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    public TicketStatus Status { get; set; } = TicketStatus.Received;

    public decimal EstimatedCost
    {
        get => _estimatedCost;
        set
        {
            if (value < 0m)
            {
                throw new ArgumentOutOfRangeException(nameof(EstimatedCost), value, "Estimated cost cannot be negative.");
            }

            _estimatedCost = value;
        }
    }

    public decimal? FinalCost
    {
        get => _finalCost;
        set
        {
            if (value.HasValue && value.Value < 0m)
            {
                throw new ArgumentOutOfRangeException(nameof(FinalCost), value.Value, "Final cost cannot be negative.");
            }

            _finalCost = value;
        }
    }

    public DateTime? CompletedAt { get; set; }

    public ICollection<TicketPart> TicketParts { get; set; } = new List<TicketPart>();

    public ICollection<TicketStatusLog> StatusLogs { get; set; } = new List<TicketStatusLog>();
}
