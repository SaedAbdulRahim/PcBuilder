using PcBuilder.Entities.Common;
using PcBuilder.Entities.Entities.Hardware;

namespace PcBuilder.Entities.Entities;

/// <summary>
/// Join entity capturing a hardware part consumed by a repair ticket and its unit price at usage time.
/// </summary>
public class TicketPart : BaseEntity
{
    private int _quantity = 1;
    private decimal _unitPrice;

    public TicketPart()
    {
    }

    public TicketPart(int repairTicketId, int hardwarePartId, int quantity, decimal unitPrice)
    {
        RepairTicketId = repairTicketId;
        HardwarePartId = hardwarePartId;
        Quantity = quantity;
        UnitPrice = unitPrice;
    }

    public int RepairTicketId { get; set; }

    public RepairTicket RepairTicket { get; set; } = null!;

    public int HardwarePartId { get; set; }

    public HardwarePart HardwarePart { get; set; } = null!;

    public int Quantity
    {
        get => _quantity;
        set
        {
            if (value <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(Quantity), value, "Quantity must be greater than zero.");
            }

            _quantity = value;
        }
    }

    public decimal UnitPrice
    {
        get => _unitPrice;
        set
        {
            if (value < 0m)
            {
                throw new ArgumentOutOfRangeException(nameof(UnitPrice), value, "Unit price cannot be negative.");
            }

            _unitPrice = value;
        }
    }

    public decimal LineTotal => Quantity * UnitPrice;
}
