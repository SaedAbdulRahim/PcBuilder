using PcBuilder.Entities.Enums;

namespace PcBuilder.Entities.Entities.Hardware;

/// <summary>
/// Represents a motherboard component defining socket, memory standard, and form factor compatibility.
/// </summary>
public class Motherboard : HardwarePart
{
    private string _socket = string.Empty;
    private string _memoryType = string.Empty;
    private string _formFactor = string.Empty;

    public Motherboard()
        : base(PartCategory.Motherboard)
    {
    }

    public Motherboard(
        string name,
        string brand,
        decimal price,
        int initialStock,
        string socket,
        string memoryType,
        string formFactor)
        : base(PartCategory.Motherboard, name, brand, price, initialStock)
    {
        Socket = socket;
        MemoryType = memoryType;
        FormFactor = formFactor;
    }

    public string Socket
    {
        get => _socket;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("Motherboard socket cannot be empty.", nameof(Socket));
            }

            _socket = value.Trim();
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

    public string FormFactor
    {
        get => _formFactor;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("Form factor cannot be empty.", nameof(FormFactor));
            }

            _formFactor = value.Trim();
        }
    }

    public override string GetSpecSummary() => $"{Socket} | {MemoryType} | {FormFactor}";
}
