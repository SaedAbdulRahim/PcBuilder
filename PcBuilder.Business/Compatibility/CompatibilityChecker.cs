using PcBuilder.Business.Compatibility.Rules;
using PcBuilder.Entities.Entities.Hardware;

namespace PcBuilder.Business.Compatibility;

/// <summary>
/// Executes all registered <see cref="ICompatibilityRule"/> implementations and aggregates their findings.
/// </summary>
public class CompatibilityChecker : ICompatibilityChecker
{
    private readonly IReadOnlyList<ICompatibilityRule> _rules;

    public CompatibilityChecker(IEnumerable<ICompatibilityRule> rules)
    {
        ArgumentNullException.ThrowIfNull(rules);
        _rules = rules.ToArray();
    }

    /// <summary>
    /// Creates a checker pre-configured with all four standard PC compatibility rules.
    /// </summary>
    public static CompatibilityChecker CreateDefault() =>
        new(new ICompatibilityRule[]
        {
            new SocketMatchRule(),
            new RamTypeMatchRule(),
            new PsuWattageRule(),
            new FormFactorRule()
        });

    public CompatibilityResult Check(IEnumerable<HardwarePart> selectedParts)
    {
        ArgumentNullException.ThrowIfNull(selectedParts);

        var nonNullParts = selectedParts
            .Where(part => part is not null)
            .ToArray();

        if (nonNullParts.Length == 0)
        {
            return new CompatibilityResult();
        }

        var issues = new List<CompatibilityIssue>();
        foreach (var rule in _rules)
        {
            var ruleIssues = rule.Evaluate(nonNullParts);
            if (ruleIssues.Count > 0)
            {
                issues.AddRange(ruleIssues);
            }
        }

        return new CompatibilityResult(issues);
    }
}
