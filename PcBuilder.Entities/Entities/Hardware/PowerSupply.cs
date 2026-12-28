using PcBuilder.Entities.Enums;

namespace PcBuilder.Entities.Entities.Hardware;

/// <summary>
/// Represents a power supply unit (PSU) component.
/// </summary>
public class PowerSupply : HardwarePart
{
    private int _wattage;
    private string _efficiencyRating = string.Empty;

    public PowerSupply()
        : base(PartCategory.PowerSupply)
    {
    }

    public PowerSupply(
        string name,
        string brand,
        decimal price,
        int initialStock,
        int wattage,
        string efficiencyRating)
        : base(PartCategory.PowerSupply, name, brand, price, initialStock)
    {
        Wattage = wattage;
        EfficiencyRating = efficiencyRating;
    }

    public int Wattage
    {
        get => _wattage;
        set
        {
            if (value <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(Wattage), value, "PSU wattage must be greater than zero.");
            }

            _wattage = value;
        }
    }

    public string EfficiencyRating
    {
        get => _efficiencyRating;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("Efficiency rating cannot be empty.", nameof(EfficiencyRating));
            }

            _efficiencyRating = value.Trim();
        }
    }

    public override string GetSpecSummary() => $"{Wattage}W | {EfficiencyRating}";
}
