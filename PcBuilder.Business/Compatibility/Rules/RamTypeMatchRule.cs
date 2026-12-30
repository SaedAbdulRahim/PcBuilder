using PcBuilder.Entities.Entities.Hardware;

namespace PcBuilder.Business.Compatibility.Rules;

/// <summary>
/// Verifies that every selected RAM module matches the Motherboard memory standard (e.g., DDR4 vs DDR5).
/// </summary>
public class RamTypeMatchRule : ICompatibilityRule
{
    public string RuleName => nameof(RamTypeMatchRule);

    public IReadOnlyList<CompatibilityIssue> Evaluate(IReadOnlyCollection<HardwarePart> selectedParts)
    {
        ArgumentNullException.ThrowIfNull(selectedParts);

        var motherboard = selectedParts.OfType<Motherboard>().FirstOrDefault();
        if (motherboard is null)
        {
            return Array.Empty<CompatibilityIssue>();
        }

        var ramModules = selectedParts.OfType<Ram>().ToArray();
        if (ramModules.Length == 0)
        {
            return Array.Empty<CompatibilityIssue>();
        }

        var issues = new List<CompatibilityIssue>();
        foreach (var ram in ramModules)
        {
            if (!string.Equals(ram.MemoryType.Trim(), motherboard.MemoryType.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                issues.Add(new CompatibilityIssue(
                    RuleName,
                    CompatibilitySeverity.Error,
                    $"Seçilen bellek tipi ({ram.MemoryType} - {ram.Name}) anakartın desteklediği bellek tipi ({motherboard.MemoryType}) ile uyumlu değil."));
            }
        }

        return issues;
    }
}
