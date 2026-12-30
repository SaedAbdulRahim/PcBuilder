using PcBuilder.Entities.Entities.Hardware;

namespace PcBuilder.Business.Compatibility;

/// <summary>
/// Coordinates evaluation of all registered <see cref="ICompatibilityRule"/> strategies against a set of parts.
/// </summary>
public interface ICompatibilityChecker
{
    CompatibilityResult Check(IEnumerable<HardwarePart> selectedParts);
}
