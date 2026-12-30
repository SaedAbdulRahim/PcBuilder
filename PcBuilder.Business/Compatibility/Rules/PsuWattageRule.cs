using PcBuilder.Entities.Entities.Hardware;

namespace PcBuilder.Business.Compatibility.Rules;

/// <summary>
/// Verifies that the selected PowerSupply wattage covers CPU TDP + GPU TDP plus safety headroom (default 150W).
/// </summary>
public class PsuWattageRule : ICompatibilityRule
{
    public const int DefaultHeadroomWatts = 150;
    public const int LowMarginThresholdWatts = 50;

    private readonly int _headroomWatts;

    public PsuWattageRule(int headroomWatts = DefaultHeadroomWatts)
    {
        if (headroomWatts < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(headroomWatts), headroomWatts, "Headroom watts cannot be negative.");
        }

        _headroomWatts = headroomWatts;
    }

    public string RuleName => nameof(PsuWattageRule);

    public IReadOnlyList<CompatibilityIssue> Evaluate(IReadOnlyCollection<HardwarePart> selectedParts)
    {
        ArgumentNullException.ThrowIfNull(selectedParts);

        var psu = selectedParts.OfType<PowerSupply>().FirstOrDefault();
        if (psu is null)
        {
            return Array.Empty<CompatibilityIssue>();
        }

        var cpu = selectedParts.OfType<Cpu>().FirstOrDefault();
        var gpu = selectedParts.OfType<Gpu>().FirstOrDefault();

        if (cpu is null && gpu is null)
        {
            return Array.Empty<CompatibilityIssue>();
        }

        var componentTdp = (cpu?.TdpWatts ?? 0) + (gpu?.TdpWatts ?? 0);
        var requiredWattage = componentTdp + _headroomWatts;

        if (psu.Wattage < requiredWattage)
        {
            return new[]
            {
                new CompatibilityIssue(
                    RuleName,
                    CompatibilitySeverity.Error,
                    $"Güç kaynağı kapasitesi ({psu.Wattage}W) yetersiz. Sistem tüketimi ({componentTdp}W) ve {_headroomWatts}W güvenlik payı için en az {requiredWattage}W güç kaynağı gereklidir.")
            };
        }

        return Array.Empty<CompatibilityIssue>();
    }
}
