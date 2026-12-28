using PcBuilder.Entities.Common;
using PcBuilder.Entities.Entities.Hardware;

namespace PcBuilder.Entities.Entities;

/// <summary>
/// Join entity representing a selected hardware part within a saved system build.
/// </summary>
public class BuildItem : BaseEntity
{
    private int _quantity = 1;
    private decimal _unitPrice;

    public BuildItem()
    {
    }

    public BuildItem(int systemBuildId, int hardwarePartId, int quantity, decimal unitPrice)
    {
        SystemBuildId = systemBuildId;
        HardwarePartId = hardwarePartId;
        Quantity = quantity;
        UnitPrice = unitPrice;
    }

    public int SystemBuildId { get; set; }

    public SystemBuild SystemBuild { get; set; } = null!;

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
