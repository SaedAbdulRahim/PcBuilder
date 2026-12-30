using PcBuilder.Entities.Entities.Hardware;

namespace PcBuilder.Tests;

public class HardwarePartStockTests
{
    [Fact]
    public void DecreaseStock_WithValidQuantity_DeductsFromStockQuantity()
    {
        var gpu = new Gpu("RTX 4060 OC", "ASUS", 13400m, initialStock: 5, vramGb: 8, tdpWatts: 115);

        gpu.DecreaseStock(2);

        Assert.Equal(3, gpu.StockQuantity);
        Assert.True(gpu.IsLowStock());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-10)]
    public void DecreaseStock_WithZeroOrNegativeQuantity_ThrowsArgumentOutOfRangeException(int invalidQuantity)
    {
        var cpu = new Cpu("Ryzen 5 7600", "AMD", 7850m, initialStock: 8, socket: "AM5", coreCount: 6, tdpWatts: 65);

        Assert.Throws<ArgumentOutOfRangeException>(() => cpu.DecreaseStock(invalidQuantity));
        Assert.Equal(8, cpu.StockQuantity);
    }

    [Fact]
    public void DecreaseStock_WhenQuantityExceedsAvailableStock_ThrowsInvalidOperationExceptionAndPreservesStock()
    {
        var psu = new PowerSupply("Focus GX-1000", "Seasonic", 8450m, initialStock: 2, wattage: 1000, efficiencyRating: "80+ Gold");

        Assert.Throws<InvalidOperationException>(() => psu.DecreaseStock(3));
        Assert.Equal(2, psu.StockQuantity);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void IncreaseStock_WithZeroOrNegativeQuantity_ThrowsArgumentOutOfRangeException(int invalidQuantity)
    {
        var ram = new Ram("Vengeance 32GB", "Corsair", 4850m, initialStock: 4, capacityGb: 32, memoryType: "DDR5", speedMhz: 6000);

        Assert.Throws<ArgumentOutOfRangeException>(() => ram.IncreaseStock(invalidQuantity));
        Assert.Equal(4, ram.StockQuantity);
    }

    [Fact]
    public void IncreaseStock_WithPositiveQuantity_IncrementsStockQuantity()
    {
        var storage = new Storage("990 PRO 1TB", "Samsung", 4350m, initialStock: 3, capacityGb: 1000, storageType: "NVMe M.2");

        storage.IncreaseStock(4);

        Assert.Equal(7, storage.StockQuantity);
        Assert.False(storage.IsLowStock());
    }
}
