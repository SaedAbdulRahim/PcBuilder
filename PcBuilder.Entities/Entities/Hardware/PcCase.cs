using PcBuilder.Entities.Enums;

namespace PcBuilder.Entities.Entities.Hardware;

/// <summary>
/// Represents a PC chassis/case with supported motherboard form factors.
/// </summary>
public class PcCase : HardwarePart
{
    private string _supportedFormFactors = string.Empty;

    public PcCase()
        : base(PartCategory.PcCase)
    {
    }

    public PcCase(string name, string brand, decimal price, int initialStock, string supportedFormFactors)
        : base(PartCategory.PcCase, name, brand, price, initialStock)
    {
        SupportedFormFactors = supportedFormFactors;
    }

    /// <summary>
    /// Comma-separated list of supported motherboard form factors (e.g., "ATX, Micro-ATX, Mini-ITX").
    /// </summary>
    public string SupportedFormFactors
    {
        get => _supportedFormFactors;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("Supported form factors cannot be empty.", nameof(SupportedFormFactors));
            }

            _supportedFormFactors = value.Trim();
        }
    }

    /// <summary>
    /// Checks exact (case-insensitive) membership against the comma-separated SupportedFormFactors list.
    /// Avoids false substring matches such as "ATX" matching "Micro-ATX".
    /// </summary>
    public bool SupportsFormFactor(string formFactor)
    {
        if (string.IsNullOrWhiteSpace(formFactor))
        {
            return false;
        }

        var target = formFactor.Trim();
        return SupportedFormFactors
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Any(supported => string.Equals(supported, target, StringComparison.OrdinalIgnoreCase));
    }

    public override string GetSpecSummary() => $"Form Factors: {SupportedFormFactors}";
}
