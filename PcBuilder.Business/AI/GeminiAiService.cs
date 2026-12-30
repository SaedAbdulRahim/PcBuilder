using System.Diagnostics;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using PcBuilder.Business.Common;
using PcBuilder.Business.Compatibility;
using PcBuilder.Business.Services;
using PcBuilder.Entities.Entities.Hardware;
using PcBuilder.Entities.Enums;

namespace PcBuilder.Business.AI;

/// <summary>
/// Calls the Google Gemini <c>v1beta/models/{model}:generateContent</c> REST endpoint with structured JSON
/// (<c>responseMimeType = "application/json"</c> and <c>responseSchema</c>) and automatically falls back
/// to <see cref="OfflineAiFallbackService"/> on missing keys, network errors, timeouts, or invalid responses.
/// Diagnostics are logged via <see cref="Debug.WriteLine(string)"/> without ever exposing the API key.
/// </summary>
public sealed class GeminiAiService : IAiService
{
    private const string GeminiEndpointTemplate =
        "https://generativelanguage.googleapis.com/v1beta/models/{0}:generateContent";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly HttpClient _httpClient;
    private readonly AiSettings _settings;
    private readonly ICompatibilityChecker _compatibilityChecker;
    private readonly OfflineAiFallbackService _fallbackService;

    public GeminiAiService(
        HttpClient httpClient,
        AiSettings settings,
        ICompatibilityChecker compatibilityChecker,
        OfflineAiFallbackService fallbackService)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _compatibilityChecker = compatibilityChecker ?? throw new ArgumentNullException(nameof(compatibilityChecker));
        _fallbackService = fallbackService ?? throw new ArgumentNullException(nameof(fallbackService));
    }

    public async Task<ServiceResult<AiBuildRecommendation>> RecommendBuildAsync(
        decimal budgetTl,
        string useCase,
        IReadOnlyList<HardwarePart> inStockParts,
        CancellationToken ct = default)
    {
        if (budgetTl <= 0m)
        {
            return ServiceResult<AiBuildRecommendation>.Fail("Bütçe tutarı sıfırdan büyük olmalıdır.");
        }

        if (inStockParts is null || inStockParts.Count == 0)
        {
            return ServiceResult<AiBuildRecommendation>.Fail("Öneri oluşturmak için stokta donanım parçası bulunamadı.");
        }

        var activeInStock = inStockParts
            .Where(p => p is not null && p.IsActive && p.StockQuantity > 0)
            .ToList();

        if (activeInStock.Count == 0)
        {
            return ServiceResult<AiBuildRecommendation>.Fail("Stokta kullanılabilir aktif donanım parçası bulunamadı.");
        }

        if (!_settings.HasValidApiKey())
        {
            const string reason = "appsettings.json içinde geçerli bir Gemini ApiKey tanımlı değil (şablon değer).";
            LogFallback("RecommendBuildAsync", reason);
            return _fallbackService.RecommendBuild(budgetTl, useCase, activeInStock, reason);
        }

        try
        {
            var compactCatalog = activeInStock.Select(MapPartForPrompt).ToList();
            var catalogJson = JsonSerializer.Serialize(compactCatalog, JsonOptions);
            var normalizedUseCase = string.IsNullOrWhiteSpace(useCase) ? "Genel Amaçlı" : useCase.Trim();

            var prompt =
                "Sen uzman bir bilgisayar sistem toplama danışmanısın.\n" +
                $"Kullanıcının hedef bütçesi: {budgetTl:F0} TL.\n" +
                $"Kullanım amacı: {normalizedUseCase}.\n\n" +
                "Aşağıdaki JSON listesinde SADECE stokta bulunan donanım parçaları yer almaktadır. " +
                "Yalnızca bu listedeki gerçek 'id' değerlerini kullanarak her kategoriden (Cpu, Motherboard, Gpu, Ram, Storage, PowerSupply, PcCase) tam 1'er parça seç:\n" +
                "1. İşlemci (Cpu) soketi ile Anakart (Motherboard) soketi birebir aynı olmalıdır.\n" +
                "2. RAM memoryType değeri ile Anakart memoryType değeri (DDR4 / DDR5) birebir aynı olmalıdır.\n" +
                "3. PowerSupply wattage değeri en az (Cpu tdpWatts + Gpu tdpWatts + 150) W olmalıdır.\n" +
                "4. Anakart formFactor değeri, PcCase supportedFormFactors listesinde desteklenmelidir.\n" +
                "5. Toplam fiyat mümkün olduğunca hedef bütçeyi aşmamalı ve bütçeyi kullanım amacına uygun değerlendirmelidir.\n" +
                "6. 'explanationTr' alanında seçimin neden uyumlu ve bu bütçe/kullanım amacı için ideal olduğunu 2-4 cümlelik akıcı Türkçe ile açıkla.\n\n" +
                $"STOKTAKİ PARÇALAR:\n{catalogJson}";

            var (rawJson, failureReason) = await SendStructuredPromptAsync(
                prompt,
                BuildRecommendationResponseSchema(),
                ct);

            if (string.IsNullOrWhiteSpace(rawJson))
            {
                var reason = failureReason ?? "Gemini API boş yanıt döndürdü.";
                LogFallback("RecommendBuildAsync", reason);
                return _fallbackService.RecommendBuild(budgetTl, useCase, activeInStock, reason);
            }

            var dto = JsonSerializer.Deserialize<GeminiBuildResponseDto>(rawJson, JsonOptions);
            if (dto is null)
            {
                const string reason = "Gemini JSON yanıtı çözümlenemedi.";
                LogFallback("RecommendBuildAsync", reason);
                return _fallbackService.RecommendBuild(budgetTl, useCase, activeInStock, reason);
            }

            var requestedByCategory = new Dictionary<PartCategory, int>
            {
                [PartCategory.Cpu] = dto.CpuPartId,
                [PartCategory.Motherboard] = dto.MotherboardPartId,
                [PartCategory.Gpu] = dto.GpuPartId,
                [PartCategory.Ram] = dto.RamPartId,
                [PartCategory.Storage] = dto.StoragePartId,
                [PartCategory.PowerSupply] = dto.PowerSupplyPartId,
                [PartCategory.PcCase] = dto.PcCasePartId
            };

            var pickedParts = TryResolveAndRepairPicks(requestedByCategory, activeInStock);
            if (pickedParts is null || !_compatibilityChecker.Check(pickedParts).IsCompatible)
            {
                const string reason = "Gemini seçimi stoktaki uyumluluk kurallarını sağlamadığı için kural motoru devreye alındı.";
                LogFallback("RecommendBuildAsync", reason);
                return _fallbackService.RecommendBuild(budgetTl, useCase, activeInStock, reason);
            }

            var finalIds = pickedParts.ToDictionary(p => p.Category, p => p.Id);
            var explanationTr = string.IsNullOrWhiteSpace(dto.ExplanationTr)
                ? $"'{normalizedUseCase}' kullanım amacı ve {budgetTl:N2} ₺ bütçe hedefi için uyumlu bileşenler seçildi."
                : dto.ExplanationTr.Trim();

            return ServiceResult<AiBuildRecommendation>.Ok(new AiBuildRecommendation
            {
                SelectedPartIds = finalIds,
                ExplanationTr = explanationTr,
                EstimatedTotalTl = pickedParts.Sum(p => p.Price),
                IsOfflineFallback = false,
                StatusNoticeTr = null
            });
        }
        catch (Exception ex)
        {
            var reason = SanitizeDiagnostic($"İstek hatası ({ex.GetType().Name}): {ex.Message}");
            LogFallback("RecommendBuildAsync", reason);
            return _fallbackService.RecommendBuild(budgetTl, useCase, activeInStock, reason);
        }
    }

    public async Task<ServiceResult<AiFaultTriageResult>> TriageFaultAsync(
        DeviceType deviceType,
        string brandModel,
        string faultDescription,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(faultDescription))
        {
            return ServiceResult<AiFaultTriageResult>.Fail("Analiz için arıza açıklaması boş olamaz.");
        }

        if (!_settings.HasValidApiKey())
        {
            const string reason = "appsettings.json içinde geçerli bir Gemini ApiKey tanımlı değil (şablon değer).";
            LogFallback("TriageFaultAsync", reason);
            return _fallbackService.TriageFault(deviceType, brandModel, faultDescription, reason);
        }

        try
        {
            var prompt =
                "Sen deneyimli bir bilgisayar teknik servis arıza teşhis uzmanısın.\n" +
                $"Cihaz Türü: {deviceType}\n" +
                $"Marka / Model: {(string.IsNullOrWhiteSpace(brandModel) ? "Belirtilmedi" : brandModel.Trim())}\n" +
                $"Müşteri Arıza Açıklaması: {faultDescription.Trim()}\n\n" +
                "Lütfen tüm yanıt alanlarını net, pratik ve teknik açıdan doğru Türkçe olarak üret:\n" +
                "- probableCausesTr: En olası 3-4 arıza nedeni.\n" +
                "- diagnosticStepsTr: Teknisyenin sırasıyla uygulaması gereken 3-5 somut test/kontrol adımı.\n" +
                "- recommendedPartsToCheckTr: Kontrol edilmesi veya test edilmesi gereken 2-4 donanım parçası.\n" +
                "- summaryTr: Servis kaydının teşhis notlarına doğrudan eklenebilecek 1-2 cümlelik kısa teknik özet.";

            var (rawJson, failureReason) = await SendStructuredPromptAsync(
                prompt,
                BuildFaultTriageResponseSchema(),
                ct);

            if (string.IsNullOrWhiteSpace(rawJson))
            {
                var reason = failureReason ?? "Gemini API boş yanıt döndürdü.";
                LogFallback("TriageFaultAsync", reason);
                return _fallbackService.TriageFault(deviceType, brandModel, faultDescription, reason);
            }

            var dto = JsonSerializer.Deserialize<GeminiFaultTriageResponseDto>(rawJson, JsonOptions);
            if (dto is null ||
                dto.ProbableCausesTr is null || dto.ProbableCausesTr.Count == 0 ||
                dto.DiagnosticStepsTr is null || dto.DiagnosticStepsTr.Count == 0 ||
                string.IsNullOrWhiteSpace(dto.SummaryTr))
            {
                const string reason = "Gemini JSON teşhis alanları eksik döndü.";
                LogFallback("TriageFaultAsync", reason);
                return _fallbackService.TriageFault(deviceType, brandModel, faultDescription, reason);
            }

            return ServiceResult<AiFaultTriageResult>.Ok(new AiFaultTriageResult
            {
                ProbableCausesTr = CleanList(dto.ProbableCausesTr),
                DiagnosticStepsTr = CleanList(dto.DiagnosticStepsTr),
                RecommendedPartsToCheckTr = CleanList(dto.RecommendedPartsToCheckTr),
                SummaryTr = dto.SummaryTr.Trim(),
                IsOfflineFallback = false,
                StatusNoticeTr = null
            });
        }
        catch (Exception ex)
        {
            var reason = SanitizeDiagnostic($"İstek hatası ({ex.GetType().Name}): {ex.Message}");
            LogFallback("TriageFaultAsync", reason);
            return _fallbackService.TriageFault(deviceType, brandModel, faultDescription, reason);
        }
    }

    public async Task<ServiceResult<AiCustomerMessageDraft>> GenerateCustomerMessageAsync(
        string customerName,
        string deviceSummary,
        TicketStatus status,
        string? diagnosisNotes,
        decimal? estimatedOrFinalCost,
        CancellationToken ct = default)
    {
        if (!_settings.HasValidApiKey())
        {
            const string reason = "appsettings.json içinde geçerli bir Gemini ApiKey tanımlı değil (şablon değer).";
            LogFallback("GenerateCustomerMessageAsync", reason);
            return _fallbackService.GenerateCustomerMessage(
                customerName,
                deviceSummary,
                status,
                diagnosisNotes,
                estimatedOrFinalCost,
                reason);
        }

        try
        {
            var statusTr = TicketStatusWorkflow.GetStatusLabel(status);
            var costLine = estimatedOrFinalCost.HasValue && estimatedOrFinalCost.Value > 0m
                ? $"{estimatedOrFinalCost.Value:N2} TL"
                : "Belirtilmedi";

            var prompt =
                "Sen kurumsal ve nazik bir bilgisayar teknik servis müşteri iletişim asistanısın.\n" +
                $"Müşteri Adı: {(string.IsNullOrWhiteSpace(customerName) ? "Değerli Müşterimiz" : customerName.Trim())}\n" +
                $"Cihaz: {(string.IsNullOrWhiteSpace(deviceSummary) ? "Bilgisayar" : deviceSummary.Trim())}\n" +
                $"Güncel Servis Durumu: {statusTr}\n" +
                $"Teşhis / Servis Notu: {(string.IsNullOrWhiteSpace(diagnosisNotes) ? "Yok" : diagnosisNotes.Trim())}\n" +
                $"Tutar Bilgisi: {costLine}\n\n" +
                "Müşteriye SMS veya WhatsApp üzerinden gönderilebilecek, 2-3 cümlelik, kibar, güven verici ve net bir Türkçe bilgilendirme mesajı ('messageTr') oluştur. " +
                "Mesajın sonunda '- PcBuilder Teknik Servis' imzası yer alsın.";

            var (rawJson, failureReason) = await SendStructuredPromptAsync(
                prompt,
                BuildCustomerMessageResponseSchema(),
                ct);

            if (string.IsNullOrWhiteSpace(rawJson))
            {
                var reason = failureReason ?? "Gemini API boş yanıt döndürdü.";
                LogFallback("GenerateCustomerMessageAsync", reason);
                return _fallbackService.GenerateCustomerMessage(
                    customerName,
                    deviceSummary,
                    status,
                    diagnosisNotes,
                    estimatedOrFinalCost,
                    reason);
            }

            var dto = JsonSerializer.Deserialize<GeminiCustomerMessageDto>(rawJson, JsonOptions);
            if (dto is null || string.IsNullOrWhiteSpace(dto.MessageTr))
            {
                const string reason = "Gemini müşteri mesajı alanı boş döndü.";
                LogFallback("GenerateCustomerMessageAsync", reason);
                return _fallbackService.GenerateCustomerMessage(
                    customerName,
                    deviceSummary,
                    status,
                    diagnosisNotes,
                    estimatedOrFinalCost,
                    reason);
            }

            return ServiceResult<AiCustomerMessageDraft>.Ok(new AiCustomerMessageDraft
            {
                MessageTr = dto.MessageTr.Trim(),
                IsOfflineFallback = false,
                StatusNoticeTr = null
            });
        }
        catch (Exception ex)
        {
            var reason = SanitizeDiagnostic($"İstek hatası ({ex.GetType().Name}): {ex.Message}");
            LogFallback("GenerateCustomerMessageAsync", reason);
            return _fallbackService.GenerateCustomerMessage(
                customerName,
                deviceSummary,
                status,
                diagnosisNotes,
                estimatedOrFinalCost,
                reason);
        }
    }

    private List<HardwarePart>? TryResolveAndRepairPicks(
        IReadOnlyDictionary<PartCategory, int> requestedIds,
        List<HardwarePart> activeInStock)
    {
        Cpu? cpu = activeInStock.OfType<Cpu>().FirstOrDefault(p => p.Id == requestedIds.GetValueOrDefault(PartCategory.Cpu));
        Motherboard? board = activeInStock.OfType<Motherboard>().FirstOrDefault(p => p.Id == requestedIds.GetValueOrDefault(PartCategory.Motherboard));
        Gpu? gpu = activeInStock.OfType<Gpu>().FirstOrDefault(p => p.Id == requestedIds.GetValueOrDefault(PartCategory.Gpu));
        Ram? ram = activeInStock.OfType<Ram>().FirstOrDefault(p => p.Id == requestedIds.GetValueOrDefault(PartCategory.Ram));
        Storage? storage = activeInStock.OfType<Storage>().FirstOrDefault(p => p.Id == requestedIds.GetValueOrDefault(PartCategory.Storage));
        PowerSupply? psu = activeInStock.OfType<PowerSupply>().FirstOrDefault(p => p.Id == requestedIds.GetValueOrDefault(PartCategory.PowerSupply));
        PcCase? pcCase = activeInStock.OfType<PcCase>().FirstOrDefault(p => p.Id == requestedIds.GetValueOrDefault(PartCategory.PcCase));

        if (cpu is null || gpu is null || storage is null)
        {
            return null;
        }

        // Repair socket mismatch on Motherboard if needed
        if (board is null || !string.Equals(board.Socket.Trim(), cpu.Socket.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            board = activeInStock.OfType<Motherboard>()
                .OrderBy(m => m.Price)
                .FirstOrDefault(m => string.Equals(m.Socket.Trim(), cpu.Socket.Trim(), StringComparison.OrdinalIgnoreCase));
            if (board is null)
            {
                return null;
            }
        }

        // Repair DDR memory mismatch on RAM if needed
        if (ram is null || !string.Equals(ram.MemoryType.Trim(), board.MemoryType.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            ram = activeInStock.OfType<Ram>()
                .OrderBy(r => r.Price)
                .FirstOrDefault(r => string.Equals(r.MemoryType.Trim(), board.MemoryType.Trim(), StringComparison.OrdinalIgnoreCase));
            if (ram is null)
            {
                return null;
            }
        }

        // Repair PSU wattage deficit if needed
        var minWatts = cpu.TdpWatts + gpu.TdpWatts + 150;
        if (psu is null || psu.Wattage < minWatts)
        {
            psu = activeInStock.OfType<PowerSupply>()
                .OrderBy(p => p.Price)
                .FirstOrDefault(p => p.Wattage >= minWatts);
            if (psu is null)
            {
                return null;
            }
        }

        // Repair case form-factor mismatch if needed
        if (pcCase is null || !pcCase.SupportsFormFactor(board.FormFactor))
        {
            pcCase = activeInStock.OfType<PcCase>()
                .OrderBy(c => c.Price)
                .FirstOrDefault(c => c.SupportsFormFactor(board.FormFactor));
            if (pcCase is null)
            {
                return null;
            }
        }

        return new List<HardwarePart>(7) { cpu, board, gpu, ram, storage, psu, pcCase };
    }

    private async Task<(string? RawJson, string? FailureReason)> SendStructuredPromptAsync(
        string promptText,
        object responseSchema,
        CancellationToken outerCancellationToken)
    {
        var model = string.IsNullOrWhiteSpace(_settings.Model)
            ? AiSettings.DefaultModel
            : _settings.Model.Trim();

        var timeoutSeconds = _settings.TimeoutSeconds > 0
            ? _settings.TimeoutSeconds
            : AiSettings.DefaultTimeoutSeconds;

        var url = string.Format(GeminiEndpointTemplate, Uri.EscapeDataString(model));

        // Note: Do NOT include temperature, topP, or topK in generationConfig for gemini-3.5-flash-lite.
        var payload = new
        {
            contents = new[]
            {
                new
                {
                    parts = new[]
                    {
                        new { text = promptText }
                    }
                }
            },
            generationConfig = new
            {
                responseMimeType = "application/json",
                responseSchema
            }
        };

        var jsonBody = JsonSerializer.Serialize(payload, JsonOptions);
        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(jsonBody, Encoding.UTF8, "application/json")
        };
        request.Headers.Add("x-goog-api-key", _settings.ApiKey.Trim());

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(outerCancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));

        using var response = await _httpClient.SendAsync(request, timeoutCts.Token);
        if (!response.IsSuccessStatusCode)
        {
            var errText = await response.Content.ReadAsStringAsync(timeoutCts.Token);
            var snippet = errText.Length > 240 ? errText[..240] + "..." : errText;
            var statusDiag = SanitizeDiagnostic($"Gemini HTTP {(int)response.StatusCode} ({response.StatusCode}): {snippet}");
            return (null, statusDiag);
        }

        var envelope = await response.Content.ReadFromJsonAsync<GeminiGenerateContentEnvelope>(
            JsonOptions,
            timeoutCts.Token);

        var parts = envelope?.Candidates?.FirstOrDefault()?.Content?.Parts;
        if (parts is null || parts.Count == 0)
        {
            return (null, "Gemini yanıtında aday içerik (candidates) bulunamadı.");
        }

        var answerPart = parts.LastOrDefault(p => p.Thought != true && !string.IsNullOrWhiteSpace(p.Text))
                         ?? parts.LastOrDefault(p => !string.IsNullOrWhiteSpace(p.Text));

        return (answerPart?.Text?.Trim(), null);
    }

    private void LogFallback(string operationName, string reason)
    {
        var safeReason = SanitizeDiagnostic(reason);
        Debug.WriteLine($"[GeminiAiService.{operationName}] Offline fallback activated. Model='{_settings.Model}'. Reason: {safeReason}");
    }

    private string SanitizeDiagnostic(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return string.Empty;
        }

        var sanitized = message;
        var key = _settings.ApiKey?.Trim();
        if (!string.IsNullOrEmpty(key) && key.Length >= 6)
        {
            sanitized = sanitized.Replace(key, "***REDACTED***", StringComparison.OrdinalIgnoreCase);
        }

        return sanitized.Replace("\r", " ").Replace("\n", " ").Trim();
    }

    private static object MapPartForPrompt(HardwarePart part) =>
        part switch
        {
            Cpu cpu => new
            {
                id = cpu.Id,
                category = "Cpu",
                brand = cpu.Brand,
                name = cpu.Name,
                priceTl = cpu.Price,
                socket = cpu.Socket,
                coreCount = cpu.CoreCount,
                tdpWatts = cpu.TdpWatts
            },
            Motherboard board => new
            {
                id = board.Id,
                category = "Motherboard",
                brand = board.Brand,
                name = board.Name,
                priceTl = board.Price,
                socket = board.Socket,
                memoryType = board.MemoryType,
                formFactor = board.FormFactor
            },
            Gpu gpu => new
            {
                id = gpu.Id,
                category = "Gpu",
                brand = gpu.Brand,
                name = gpu.Name,
                priceTl = gpu.Price,
                vramGb = gpu.VramGb,
                tdpWatts = gpu.TdpWatts
            },
            Ram ram => new
            {
                id = ram.Id,
                category = "Ram",
                brand = ram.Brand,
                name = ram.Name,
                priceTl = ram.Price,
                capacityGb = ram.CapacityGb,
                memoryType = ram.MemoryType,
                speedMhz = ram.SpeedMhz
            },
            Storage storage => new
            {
                id = storage.Id,
                category = "Storage",
                brand = storage.Brand,
                name = storage.Name,
                priceTl = storage.Price,
                capacityGb = storage.CapacityGb,
                storageType = storage.StorageType
            },
            PowerSupply psu => new
            {
                id = psu.Id,
                category = "PowerSupply",
                brand = psu.Brand,
                name = psu.Name,
                priceTl = psu.Price,
                wattage = psu.Wattage,
                efficiencyRating = psu.EfficiencyRating
            },
            PcCase pcCase => new
            {
                id = pcCase.Id,
                category = "PcCase",
                brand = pcCase.Brand,
                name = pcCase.Name,
                priceTl = pcCase.Price,
                supportedFormFactors = pcCase.SupportedFormFactors
            },
            _ => new
            {
                id = part.Id,
                category = part.Category.ToString(),
                brand = part.Brand,
                name = part.Name,
                priceTl = part.Price,
                spec = part.GetSpecSummary()
            }
        };

    private static object BuildRecommendationResponseSchema() =>
        new
        {
            type = "OBJECT",
            properties = new
            {
                cpuPartId = new { type = "INTEGER" },
                motherboardPartId = new { type = "INTEGER" },
                gpuPartId = new { type = "INTEGER" },
                ramPartId = new { type = "INTEGER" },
                storagePartId = new { type = "INTEGER" },
                powerSupplyPartId = new { type = "INTEGER" },
                pcCasePartId = new { type = "INTEGER" },
                explanationTr = new { type = "STRING" }
            },
            required = new[]
            {
                "cpuPartId",
                "motherboardPartId",
                "gpuPartId",
                "ramPartId",
                "storagePartId",
                "powerSupplyPartId",
                "pcCasePartId",
                "explanationTr"
            }
        };

    private static object BuildFaultTriageResponseSchema() =>
        new
        {
            type = "OBJECT",
            properties = new
            {
                probableCausesTr = new
                {
                    type = "ARRAY",
                    items = new { type = "STRING" }
                },
                diagnosticStepsTr = new
                {
                    type = "ARRAY",
                    items = new { type = "STRING" }
                },
                recommendedPartsToCheckTr = new
                {
                    type = "ARRAY",
                    items = new { type = "STRING" }
                },
                summaryTr = new { type = "STRING" }
            },
            required = new[]
            {
                "probableCausesTr",
                "diagnosticStepsTr",
                "recommendedPartsToCheckTr",
                "summaryTr"
            }
        };

    private static object BuildCustomerMessageResponseSchema() =>
        new
        {
            type = "OBJECT",
            properties = new
            {
                messageTr = new { type = "STRING" }
            },
            required = new[] { "messageTr" }
        };

    private static IReadOnlyList<string> CleanList(List<string>? items) =>
        items is null
            ? Array.Empty<string>()
            : items.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()).ToArray();

    private sealed class GeminiGenerateContentEnvelope
    {
        public List<GeminiCandidate>? Candidates { get; set; }
    }

    private sealed class GeminiCandidate
    {
        public GeminiContent? Content { get; set; }
    }

    private sealed class GeminiContent
    {
        public List<GeminiPart>? Parts { get; set; }
    }

    private sealed class GeminiPart
    {
        public string? Text { get; set; }
        public bool? Thought { get; set; }
    }

    private sealed class GeminiBuildResponseDto
    {
        public int CpuPartId { get; set; }
        public int MotherboardPartId { get; set; }
        public int GpuPartId { get; set; }
        public int RamPartId { get; set; }
        public int StoragePartId { get; set; }
        public int PowerSupplyPartId { get; set; }
        public int PcCasePartId { get; set; }
        public string? ExplanationTr { get; set; }
    }

    private sealed class GeminiFaultTriageResponseDto
    {
        public List<string>? ProbableCausesTr { get; set; }
        public List<string>? DiagnosticStepsTr { get; set; }
        public List<string>? RecommendedPartsToCheckTr { get; set; }
        public string? SummaryTr { get; set; }
    }

    private sealed class GeminiCustomerMessageDto
    {
        public string? MessageTr { get; set; }
    }
}
