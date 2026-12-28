using PcBuilder.Entities.Enums;

namespace PcBuilder.Entities.Entities.Hardware;

/// <summary>
/// Represents a central processing unit (CPU) component.
/// </summary>
public class Cpu : HardwarePart
{
    private string _socket = string.Empty;
    private int _coreCount;
    private int _tdpWatts;

    public Cpu()
        : base(PartCategory.Cpu)
    {
    }

    public Cpu(string name, string brand, decimal price, int initialStock, string socket, int coreCount, int tdpWatts)
        : base(PartCategory.Cpu, name, brand, price, initialStock)
    {
        Socket = socket;
        CoreCount = coreCount;
        TdpWatts = tdpWatts;
    }

    public string Socket
    {
        get => _socket;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("CPU socket cannot be empty.", nameof(Socket));
            }

            _socket = value.Trim();
        }
    }

    public int CoreCount
    {
        get => _coreCount;
        set
        {
            if (value <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(CoreCount), value, "Core count must be greater than zero.");
            }

            _coreCount = value;
        }
    }

    public int TdpWatts
    {
        get => _tdpWatts;
        set
        {
            if (value <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(TdpWatts), value, "TDP watts must be greater than zero.");
            }

            _tdpWatts = value;
        }
    }

    public override string GetSpecSummary() => $"{Socket} | {CoreCount} Core | {TdpWatts}W TDP";
}
