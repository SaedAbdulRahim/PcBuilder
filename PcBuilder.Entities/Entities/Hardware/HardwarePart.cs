using PcBuilder.Entities.Common;
using PcBuilder.Entities.Enums;

namespace PcBuilder.Entities.Entities.Hardware;

/// <summary>
/// Abstract base class for all hardware components (mapped via EF Core Table-Per-Hierarchy).
/// Stock mutations are strictly encapsulated through IncreaseStock and DecreaseStock.
/// </summary>
public abstract class HardwarePart : BaseEntity
{
    private string _name = string.Empty;
    private string _brand = string.Empty;
    private decimal _price;
    private int _stockQuantity;

    protected HardwarePart(PartCategory category)
    {
        Category = category;
    }

    protected HardwarePart(PartCategory category, string name, string brand, decimal price, int initialStock)
    {
        Category = category;
        Name = name;
        Brand = brand;
        Price = price;
        if (initialStock < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(initialStock), initialStock, "Initial stock quantity cannot be negative.");
        }

        _stockQuantity = initialStock;
    }

    public string Name
    {
        get => _name;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("Part name cannot be empty.", nameof(Name));
            }

            _name = value.Trim();
        }
    }

    public string Brand
    {
        get => _brand;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("Part brand cannot be empty.", nameof(Brand));
            }

            _brand = value.Trim();
        }
    }

    public decimal Price
    {
        get => _price;
        set
        {
            if (value < 0m)
            {
                throw new ArgumentOutOfRangeException(nameof(Price), value, "Part price cannot be negative.");
            }

            _price = value;
        }
    }

    public int StockQuantity
    {
        get => _stockQuantity;
        private set
        {
            if (value < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(StockQuantity), value, "Stock quantity cannot be negative.");
            }

            _stockQuantity = value;
        }
    }

    public PartCategory Category { get; protected set; }

    public string SpecSummary => GetSpecSummary();

    /// <summary>
    /// Increases inventory stock by the specified positive quantity.
    /// </summary>
    public void IncreaseStock(int quantity)
    {
        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), quantity, "Quantity to add must be greater than zero.");
        }

        _stockQuantity += quantity;
        MarkUpdated();
    }

    /// <summary>
    /// Decreases inventory stock by the specified positive quantity, rejecting insufficient stock.
    /// </summary>
    public void DecreaseStock(int quantity)
    {
        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), quantity, "Quantity to deduct must be greater than zero.");
        }

        if (quantity > _stockQuantity)
        {
            throw new InvalidOperationException(
                $"Insufficient stock for '{Brand} {Name}'. Requested: {quantity}, Available: {_stockQuantity}.");
        }

        _stockQuantity -= quantity;
        MarkUpdated();
    }

    /// <summary>
    /// Indicates whether stock quantity is at or below the low-stock warning threshold.
    /// </summary>
    public bool IsLowStock(int threshold = 3) => _stockQuantity <= threshold;

    /// <summary>
    /// Returns a polymorphic, human-readable summary of technical specifications for this hardware component.
    /// </summary>
    public abstract string GetSpecSummary();

    public override string ToString() => $"{Brand} {Name}";
}
