using PcBuilder.Business.Compatibility;
using PcBuilder.Business.Compatibility.Rules;
using PcBuilder.Entities.Entities.Hardware;

namespace PcBuilder.Tests;

public class CompatibilityRulesTests
{
    [Fact]
    public void FullValidAm5Ddr5Build_PassesAllFourRules()
    {
        var checker = CompatibilityChecker.CreateDefault();
        var parts = new HardwarePart[]
        {
            new Cpu("Ryzen 7 7800X3D", "AMD", 16950m, 4, "AM5", 8, 120),
            new Motherboard("TUF Gaming B650-PLUS WIFI", "ASUS", 8750m, 5, "AM5", "DDR5", "ATX"),
            new Ram("Vengeance EXPO 32GB", "Corsair", 4850m, 8, 32, "DDR5", 6000),
            new Gpu("Gaming X Slim RTX 4070 Super", "MSI", 28900m, 4, 12, 220),
            new Storage("990 PRO 1TB", "Samsung", 4350m, 6, 1000, "NVMe M.2"),
            new PowerSupply("MAG A750GL 750W", "MSI", 4450m, 5, 750, "80+ Gold"),
            new PcCase("4000D Airflow", "Corsair", 4350m, 5, "ATX, Micro-ATX, Mini-ITX")
        };

        var result = checker.Check(parts);

        Assert.True(result.IsCompatible);
        Assert.Empty(result.Issues);
    }

    [Fact]
    public void SocketMatchRule_MatchingSockets_ReturnsNoIssues()
    {
        var rule = new SocketMatchRule();
        var parts = new HardwarePart[]
        {
            new Cpu("Core i5-14600K", "Intel", 11250m, 5, "LGA1700", 14, 125),
            new Motherboard("MAG B760 Tomahawk", "MSI", 7400m, 5, "lga1700", "DDR4", "ATX")
        };

        var issues = rule.Evaluate(parts);

        Assert.Empty(issues);
    }

    [Fact]
    public void SocketMatchRule_MismatchedSockets_ReturnsErrorIssue()
    {
        var rule = new SocketMatchRule();
        var parts = new HardwarePart[]
        {
            new Cpu("Ryzen 5 7600", "AMD", 7850m, 5, "AM5", 6, 65),
            new Motherboard("PRIME H610M-K D4", "ASUS", 3250m, 5, "LGA1700", "DDR4", "Micro-ATX")
        };

        var issues = rule.Evaluate(parts);

        var issue = Assert.Single(issues);
        Assert.Equal(CompatibilitySeverity.Error, issue.Severity);
        Assert.Contains("AM5", issue.Message);
        Assert.Contains("LGA1700", issue.Message);
    }

    [Fact]
    public void RamTypeMatchRule_MatchingMemoryTypes_ReturnsNoIssues()
    {
        var rule = new RamTypeMatchRule();
        var parts = new HardwarePart[]
        {
            new Motherboard("PRO B650M-P", "MSI", 5450m, 5, "AM5", "DDR5", "Micro-ATX"),
            new Ram("Trident Z5 Neo 32GB", "G.Skill", 5650m, 5, 32, "DDR5", 6000)
        };

        var issues = rule.Evaluate(parts);

        Assert.Empty(issues);
    }

    [Fact]
    public void RamTypeMatchRule_Ddr4OnDdr5Motherboard_ReturnsErrorIssue()
    {
        var rule = new RamTypeMatchRule();
        var parts = new HardwarePart[]
        {
            new Motherboard("TUF Gaming B650-PLUS WIFI", "ASUS", 8750m, 5, "AM5", "DDR5", "ATX"),
            new Ram("Vengeance LPX 16GB", "Corsair", 1650m, 10, 16, "DDR4", 3200)
        };

        var issues = rule.Evaluate(parts);

        var issue = Assert.Single(issues);
        Assert.Equal(CompatibilitySeverity.Error, issue.Severity);
        Assert.Contains("DDR4", issue.Message);
        Assert.Contains("DDR5", issue.Message);
    }

    [Fact]
    public void PsuWattageRule_SufficientWattageIncludingHeadroom_ReturnsNoIssues()
    {
        var rule = new PsuWattageRule(); // 150W headroom
        var parts = new HardwarePart[]
        {
            new Cpu("Ryzen 7 7800X3D", "AMD", 16950m, 2, "AM5", 8, 120),
            new Gpu("RTX 4070 Super", "MSI", 28900m, 5, 12, 220),
            new PowerSupply("CX650", "Corsair", 2650m, 5, 650, "80+ Bronze") // 120 + 220 + 150 = 490W <= 650W
        };

        var issues = rule.Evaluate(parts);

        Assert.Empty(issues);
    }

    [Fact]
    public void PsuWattageRule_UnderpoweredPsu_ReturnsErrorIssue()
    {
        var rule = new PsuWattageRule(); // 150W headroom
        var parts = new HardwarePart[]
        {
            new Cpu("Ryzen 9 9950X", "AMD", 26400m, 3, "AM5", 16, 170),
            new Gpu("RX 7900 XTX", "ASUS", 43900m, 2, 24, 355),
            new PowerSupply("HYPER 550W", "FSP", 1950m, 5, 550, "80+ Bronze") // 170 + 355 + 150 = 675W > 550W
        };

        var issues = rule.Evaluate(parts);

        var issue = Assert.Single(issues);
        Assert.Equal(CompatibilitySeverity.Error, issue.Severity);
        Assert.Contains("675W", issue.Message);
    }

    [Fact]
    public void FormFactorRule_SupportedFormFactor_ReturnsNoIssues()
    {
        var rule = new FormFactorRule();
        var parts = new HardwarePart[]
        {
            new Motherboard("PRO B650M-P", "MSI", 5450m, 5, "AM5", "DDR5", "Micro-ATX"),
            new PcCase("Prime AP201", "ASUS", 3350m, 5, "Micro-ATX, Mini-ITX")
        };

        var issues = rule.Evaluate(parts);

        Assert.Empty(issues);
    }

    [Fact]
    public void FormFactorRule_AtxMotherboardInMicroAtxOnlyCase_ReturnsErrorWithoutSubstringFalsePositive()
    {
        var rule = new FormFactorRule();
        var parts = new HardwarePart[]
        {
            new Motherboard("X670E AORUS Elite AX", "Gigabyte", 13900m, 4, "AM5", "DDR5", "ATX"),
            new PcCase("Prime AP201", "ASUS", 3350m, 5, "Micro-ATX, Mini-ITX")
        };

        var issues = rule.Evaluate(parts);

        var issue = Assert.Single(issues);
        Assert.Equal(CompatibilitySeverity.Error, issue.Severity);
        Assert.Contains("ATX", issue.Message);
    }
}
