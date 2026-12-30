using PcBuilder.Entities.Entities.Hardware;

namespace PcBuilder.Business.Compatibility.Rules;

/// <summary>
/// Verifies that the selected PcCase supports the selected Motherboard form factor.
/// </summary>
public class FormFactorRule : ICompatibilityRule
{
    public string RuleName => nameof(FormFactorRule);

    public IReadOnlyList<CompatibilityIssue> Evaluate(IReadOnlyCollection<HardwarePart> selectedParts)
    {
        ArgumentNullException.ThrowIfNull(selectedParts);

        var motherboard = selectedParts.OfType<Motherboard>().FirstOrDefault();
        var pcCase = selectedParts.OfType<PcCase>().FirstOrDefault();

        if (motherboard is null || pcCase is null)
        {
            return Array.Empty<CompatibilityIssue>();
        }

        if (!pcCase.SupportsFormFactor(motherboard.FormFactor))
        {
            return new[]
            {
                new CompatibilityIssue(
                    RuleName,
                    CompatibilitySeverity.Error,
                    $"Anakart form faktörü ({motherboard.FormFactor}), seçilen kasanın desteklediği form faktörleri ({pcCase.SupportedFormFactors}) ile uyumlu değil.")
            };
        }

        return Array.Empty<CompatibilityIssue>();
    }
}
