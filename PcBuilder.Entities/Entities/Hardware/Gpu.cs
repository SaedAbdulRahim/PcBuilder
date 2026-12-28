using PcBuilder.Entities.Enums;

namespace PcBuilder.Entities.Entities.Hardware;

/// <summary>
/// Represents a graphics processing unit (GPU) component.
/// </summary>
public class Gpu : HardwarePart
{
    private int _vramGb;
    private int _tdpWatts;

    public Gpu()
        : base(PartCategory.Gpu)
    {
    }

    public Gpu(string name, string brand, decimal price, int initialStock, int vramGb, int tdpWatts)
        : base(PartCategory.Gpu, name, brand, price, initialStock)
    {
        VramGb = vramGb;
        TdpWatts = tdpWatts;
    }

    public int VramGb
    {
        get => _vramGb;
        set
        {
            if (value <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(VramGb), value, "VRAM capacity must be greater than zero.");
            }

            _vramGb = value;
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

    public override string GetSpecSummary() => $"{VramGb} GB VRAM | {TdpWatts}W TDP";
}
