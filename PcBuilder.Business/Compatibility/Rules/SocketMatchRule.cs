using PcBuilder.Entities.Entities.Hardware;

namespace PcBuilder.Business.Compatibility.Rules;

/// <summary>
/// Verifies that the selected CPU socket matches the selected Motherboard socket.
/// </summary>
public class SocketMatchRule : ICompatibilityRule
{
    public string RuleName => nameof(SocketMatchRule);

    public IReadOnlyList<CompatibilityIssue> Evaluate(IReadOnlyCollection<HardwarePart> selectedParts)
    {
        ArgumentNullException.ThrowIfNull(selectedParts);

        var cpu = selectedParts.OfType<Cpu>().FirstOrDefault();
        var motherboard = selectedParts.OfType<Motherboard>().FirstOrDefault();

        if (cpu is null || motherboard is null)
        {
            return Array.Empty<CompatibilityIssue>();
        }

        if (!string.Equals(cpu.Socket.Trim(), motherboard.Socket.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            return new[]
            {
                new CompatibilityIssue(
                    RuleName,
                    CompatibilitySeverity.Error,
                    $"İşlemci soketi ({cpu.Socket}) ile anakart soketi ({motherboard.Socket}) uyumlu değil.")
            };
        }

        return Array.Empty<CompatibilityIssue>();
    }
}
