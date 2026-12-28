using PcBuilder.Entities.Enums;

namespace PcBuilder.Entities.Entities.Hardware;

/// <summary>
/// Represents a system memory (RAM) module or kit.
/// </summary>
public class Ram : HardwarePart
{
    private int _capacityGb;
    private string _memoryType = string.Empty;
    private int _speedMhz;

    public Ram()
        : base(PartCategory.Ram)
    {
    }

    public Ram(
        string name,
        string brand,
        decimal price,
        int initialStock,
        int capacityGb,
        string memoryType,
        int speedMhz)
        : base(PartCategory.Ram, name, brand, price, initialStock)
    {
        CapacityGb = capacityGb;
        MemoryType = memoryType;
        SpeedMhz = speedMhz;
    }

    public int CapacityGb
    {
        get => _capacityGb;
        set
        {
            if (value <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(CapacityGb), value, "RAM capacity must be greater than zero.");
            }

            _capacityGb = value;
        }
    }

    public string MemoryType
    {
        get => _memoryType;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("Memory type cannot be empty.", nameof(MemoryType));
            }

            _memoryType = value.Trim();
        }
    }

    public int SpeedMhz
    {
        get => _speedMhz;
        set
        {
            if (value <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(SpeedMhz), value, "Memory speed must be greater than zero.");
            }

            _speedMhz = value;
        }
    }

    public override string GetSpecSummary() => $"{CapacityGb} GB {MemoryType} @ {SpeedMhz} MHz";
}
