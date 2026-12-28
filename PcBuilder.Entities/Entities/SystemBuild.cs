using PcBuilder.Entities.Common;

namespace PcBuilder.Entities.Entities;

/// <summary>
/// Represents a saved custom PC configuration built manually or via AI recommendation.
/// </summary>
public class SystemBuild : BaseEntity
{
    private string _buildName = string.Empty;
    private decimal _totalPrice;
    private string? _notes;

    public SystemBuild()
    {
    }

    public SystemBuild(string buildName, int? customerId = null, bool isAiGenerated = false, string? notes = null)
    {
        BuildName = buildName;
        CustomerId = customerId;
        IsAiGenerated = isAiGenerated;
        Notes = notes;
    }

    public string BuildName
    {
        get => _buildName;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("Build name cannot be empty.", nameof(BuildName));
            }

            _buildName = value.Trim();
        }
    }

    public int? CustomerId { get; set; }

    public Customer? Customer { get; set; }

    public decimal TotalPrice
    {
        get => _totalPrice;
        set
        {
            if (value < 0m)
            {
                throw new ArgumentOutOfRangeException(nameof(TotalPrice), value, "Total price cannot be negative.");
            }

            _totalPrice = value;
        }
    }

    public string? Notes
    {
        get => _notes;
        set => _notes = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    public bool IsAiGenerated { get; set; }

    public ICollection<BuildItem> BuildItems { get; set; } = new List<BuildItem>();

    /// <summary>
    /// Recomputes TotalPrice from the current collection of build items.
    /// </summary>
    public void RecalculateTotalPrice()
    {
        TotalPrice = BuildItems.Sum(item => item.LineTotal);
    }
}
