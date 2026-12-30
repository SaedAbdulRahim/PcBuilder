using PcBuilder.Entities.Entities.Hardware;

namespace PcBuilder.Business.Compatibility;

/// <summary>
/// Strategy interface for evaluating a specific hardware compatibility constraint across selected PC parts.
/// </summary>
public interface ICompatibilityRule
{
    string RuleName { get; }

    IReadOnlyList<CompatibilityIssue> Evaluate(IReadOnlyCollection<HardwarePart> selectedParts);
}
