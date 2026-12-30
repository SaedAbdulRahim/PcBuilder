using PcBuilder.Business.AI;
using PcBuilder.Business.Compatibility;
using PcBuilder.Entities.Entities.Hardware;
using PcBuilder.Entities.Enums;

namespace PcBuilder.Tests;

public class OfflineAiFallbackServiceTests
{
    [Fact]
    public void RecommendBuild_WithMixedSocketsAndMemoryTypes_ReturnsCompatibleSevenPartBuildWithinBudget()
    {
        var checker = CompatibilityChecker.CreateDefault();
        var fallback = new OfflineAiFallbackService(checker);
        var catalog = CreateSampleInStockCatalog();

        var result = fallback.RecommendBuild(budgetTl: 65_000m, useCase: "Oyun", inStockParts: catalog);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Data);

        var rec = result.Data!;
        Assert.True(rec.IsOfflineFallback);
        Assert.Equal(OfflineAiFallbackService.OfflineStatusNotice, rec.StatusNoticeTr);
        Assert.False(string.IsNullOrWhiteSpace(rec.ExplanationTr));
        Assert.Equal(7, rec.SelectedPartIds.Count);
        Assert.True(rec.EstimatedTotalTl <= 65_000m);

        var pickedParts = rec.SelectedPartIds.Values
            .Select(id => catalog.Single(p => p.Id == id))
            .ToList();

        var compatibility = checker.Check(pickedParts);
        Assert.True(compatibility.IsCompatible);
        Assert.Empty(compatibility.Issues);
    }

    [Fact]
    public void TriageFault_WithTurkishOverheatingAndBlueScreenSymptoms_ReturnsStructuredTurkishDiagnostics()
    {
        var checker = CompatibilityChecker.CreateDefault();
        var fallback = new OfflineAiFallbackService(checker);

        var result = fallback.TriageFault(
            DeviceType.Laptop,
            "Monster Tulpar T7",
            "Oyun sırasında aşırı ısınıyor, fanlardan yüksek ses geliyor ve mavi ekran veriyor.");

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Data);

        var triage = result.Data!;
        Assert.True(triage.IsOfflineFallback);
        Assert.Equal(OfflineAiFallbackService.OfflineStatusNotice, triage.StatusNoticeTr);
        Assert.NotEmpty(triage.ProbableCausesTr);
        Assert.NotEmpty(triage.DiagnosticStepsTr);
        Assert.NotEmpty(triage.RecommendedPartsToCheckTr);
        Assert.False(string.IsNullOrWhiteSpace(triage.SummaryTr));
    }

    [Fact]
    public async Task GeminiAiService_WhenApiKeyIsPlaceholder_AutomaticallyFallsBackToOfflineEngine()
    {
        var checker = CompatibilityChecker.CreateDefault();
        var fallback = new OfflineAiFallbackService(checker);
        var placeholderSettings = new AiSettings
        {
            ApiKey = "YOUR_GEMINI_API_KEY",
            Model = AiSettings.DefaultModel,
            TimeoutSeconds = 5
        };

        using var httpClient = new HttpClient();
        var geminiService = new GeminiAiService(httpClient, placeholderSettings, checker, fallback);
        var catalog = CreateSampleInStockCatalog();

        var buildResult = await geminiService.RecommendBuildAsync(45_000m, "Ofis / Günlük", catalog);
        var triageResult = await geminiService.TriageFaultAsync(DeviceType.Desktop, "Özel Toplama", "Cihaz hiç açılmıyor.");

        Assert.True(buildResult.IsSuccess);
        Assert.True(buildResult.Data!.IsOfflineFallback);
        Assert.Equal(7, buildResult.Data.SelectedPartIds.Count);

        Assert.True(triageResult.IsSuccess);
        Assert.True(triageResult.Data!.IsOfflineFallback);
        Assert.NotEmpty(triageResult.Data.DiagnosticStepsTr);
    }

    [Theory]
    [InlineData(TicketStatus.Received)]
    [InlineData(TicketStatus.WaitingForPart)]
    [InlineData(TicketStatus.Ready)]
    [InlineData(TicketStatus.Delivered)]
    public async Task GenerateCustomerMessageAsync_WithPlaceholderKey_ReturnsPoliteTurkishSmsDraft(TicketStatus status)
    {
        var checker = CompatibilityChecker.CreateDefault();
        var fallback = new OfflineAiFallbackService(checker);
        var settings = new AiSettings { ApiKey = "YOUR_GEMINI_API_KEY" };

        using var httpClient = new HttpClient();
        var service = new GeminiAiService(httpClient, settings, checker, fallback);

        var result = await service.GenerateCustomerMessageAsync(
            "Ahmet Yılmaz",
            "Monster Tulpar T7",
            status,
            "1TB NVMe SSD değişimi tamamlandı.",
            3150m);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Data);
        Assert.True(result.Data!.IsOfflineFallback);
        Assert.Contains("Ahmet Yılmaz", result.Data.MessageTr);
        Assert.Contains("Monster Tulpar T7", result.Data.MessageTr);
        Assert.Contains("PcBuilder Teknik Servis", result.Data.MessageTr);
    }

    private static List<HardwarePart> CreateSampleInStockCatalog()
    {
        return new List<HardwarePart>
        {
            new Cpu("Ryzen 5 7600", "AMD", 7850m, 5, "AM5", 6, 65) { Id = 1 },
            new Cpu("Core i5-13400F", "Intel", 5650m, 6, "LGA1700", 10, 65) { Id = 2 },

            new Motherboard("TUF Gaming B650-PLUS", "ASUS", 8750m, 4, "AM5", "DDR5", "ATX") { Id = 3 },
            new Motherboard("PRIME H610M-K D4", "ASUS", 3250m, 6, "LGA1700", "DDR4", "Micro-ATX") { Id = 4 },

            new Gpu("Dual RTX 4060 OC", "ASUS", 13400m, 5, 8, 115) { Id = 5 },
            new Gpu("RTX 4070 Super", "MSI", 28900m, 3, 12, 220) { Id = 6 },

            new Ram("Vengeance EXPO 32GB", "Corsair", 4850m, 6, 32, "DDR5", 6000) { Id = 7 },
            new Ram("Vengeance LPX 16GB", "Corsair", 1650m, 8, 16, "DDR4", 3200) { Id = 8 },

            new Storage("NV3 1TB", "Kingston", 2450m, 10, 1000, "NVMe M.2") { Id = 9 },

            new PowerSupply("CX650 650W", "Corsair", 2650m, 6, 650, "80+ Bronze") { Id = 10 },
            new PowerSupply("MAG A750GL 750W", "MSI", 4450m, 5, 750, "80+ Gold") { Id = 11 },

            new PcCase("4000D Airflow", "Corsair", 4350m, 4, "ATX, Micro-ATX, Mini-ITX") { Id = 12 },
            new PcCase("Prime AP201", "ASUS", 3350m, 4, "Micro-ATX, Mini-ITX") { Id = 13 }
        };
    }
}
