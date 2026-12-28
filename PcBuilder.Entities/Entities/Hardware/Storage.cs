using PcBuilder.Entities.Enums;

namespace PcBuilder.Entities.Entities.Hardware;

/// <summary>
/// Represents an SSD or HDD storage drive component.
/// </summary>
public class Storage : HardwarePart
{
    private int _capacityGb;
    private string _storageType = string.Empty;

    public Storage()
        : base(PartCategory.Storage)
    {
    }

    public Storage(string name, string brand, decimal price, int initialStock, int capacityGb, string storageType)
        : base(PartCategory.Storage, name, brand, price, initialStock)
    {
        CapacityGb = capacityGb;
        StorageType = storageType;
    }

    public int CapacityGb
    {
        get => _capacityGb;
        set
        {
            if (value <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(CapacityGb), value, "Storage capacity must be greater than zero.");
            }

            _capacityGb = value;
        }
    }

    public string StorageType
    {
        get => _storageType;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("Storage type cannot be empty.", nameof(StorageType));
            }

            _storageType = value.Trim();
        }
    }

    public override string GetSpecSummary() => $"{CapacityGb} GB {StorageType}";
}
