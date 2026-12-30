using System.Globalization;
using PcBuilder.Business.Common;
using PcBuilder.Business.Compatibility;
using PcBuilder.Entities.Entities.Hardware;
using PcBuilder.Entities.Enums;

namespace PcBuilder.Business.AI;

/// <summary>
/// Deterministic, rule-based offline fallback engine for PC build recommendations, repair fault triage,
/// and polite Turkish customer SMS / WhatsApp notifications.
/// </summary>
public sealed class OfflineAiFallbackService
{
    public const string OfflineStatusNotice = "Çevrimdışı mod — kural tabanlı öneri kullanıldı.";

    private static readonly CultureInfo TrCulture = new("tr-TR");

    private readonly ICompatibilityChecker _compatibilityChecker;

    public OfflineAiFallbackService(ICompatibilityChecker compatibilityChecker)
    {
        _compatibilityChecker = compatibilityChecker ?? throw new ArgumentNullException(nameof(compatibilityChecker));
    }

    public ServiceResult<AiBuildRecommendation> RecommendBuild(
        decimal budgetTl,
        string useCase,
        IReadOnlyList<HardwarePart> inStockParts,
        string? diagnosticReason = null)
    {
        if (budgetTl <= 0m)
        {
            return ServiceResult<AiBuildRecommendation>.Fail("Bütçe tutarı sıfırdan büyük olmalıdır.");
        }

        if (inStockParts is null || inStockParts.Count == 0)
        {
            return ServiceResult<AiBuildRecommendation>.Fail("Öneri oluşturmak için stokta donanım parçası bulunamadı.");
        }

        var available = inStockParts
            .Where(p => p is not null && p.IsActive && p.StockQuantity > 0)
            .ToList();

        if (available.Count == 0)
        {
            return ServiceResult<AiBuildRecommendation>.Fail("Stokta adedi 0'dan büyük aktif donanım parçası bulunamadı.");
        }

        var normalizedUseCase = string.IsNullOrWhiteSpace(useCase) ? "Genel Amaçlı" : useCase.Trim();
        var weights = GetCategoryWeights(normalizedUseCase);

        var cpus = available.OfType<Cpu>().OrderBy(p => p.Price).ToList();
        var boards = available.OfType<Motherboard>().OrderBy(p => p.Price).ToList();
        var gpus = available.OfType<Gpu>().OrderBy(p => p.Price).ToList();
        var rams = available.OfType<Ram>().OrderBy(p => p.Price).ToList();
        var storages = available.OfType<Storage>().OrderBy(p => p.Price).ToList();
        var psus = available.OfType<PowerSupply>().OrderBy(p => p.Price).ToList();
        var cases = available.OfType<PcCase>().OrderBy(p => p.Price).ToList();

        List<HardwarePart>? bestWithinBudget = null;
        var bestWithinBudgetScore = decimal.MinValue;

        List<HardwarePart>? cheapestCompatible = null;
        var cheapestCompatibleTotal = decimal.MaxValue;

        if (cpus.Count > 0 && boards.Count > 0 && gpus.Count > 0 &&
            rams.Count > 0 && storages.Count > 0 && psus.Count > 0 && cases.Count > 0)
        {
            var candidateStorages = PickRepresentativeCandidates(storages, budgetTl * weights[PartCategory.Storage], maxCount: 4);

            foreach (var board in boards)
            {
                var matchingCpus = cpus.Where(c =>
                    string.Equals(c.Socket.Trim(), board.Socket.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
                var matchingRams = rams.Where(r =>
                    string.Equals(r.MemoryType.Trim(), board.MemoryType.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
                var matchingCases = cases.Where(c => c.SupportsFormFactor(board.FormFactor)).ToList();

                if (matchingCpus.Count == 0 || matchingRams.Count == 0 || matchingCases.Count == 0)
                {
                    continue;
                }

                var candidateCases = PickRepresentativeCandidates(matchingCases, budgetTl * weights[PartCategory.PcCase], maxCount: 3);

                foreach (var cpu in matchingCpus)
                {
                    foreach (var ram in matchingRams)
                    {
                        foreach (var gpu in gpus)
                        {
                            var minRequiredWatts = cpu.TdpWatts + gpu.TdpWatts + 150;
                            var validPsus = psus.Where(p => p.Wattage >= minRequiredWatts).ToList();
                            if (validPsus.Count == 0)
                            {
                                continue;
                            }

                            var candidatePsus = PickRepresentativeCandidates(validPsus, budgetTl * weights[PartCategory.PowerSupply], maxCount: 2);

                            foreach (var storage in candidateStorages)
                            {
                                foreach (var psu in candidatePsus)
                                {
                                    foreach (var pcCase in candidateCases)
                                    {
                                        var combo = new List<HardwarePart>(7)
                                        {
                                            cpu, board, gpu, ram, storage, psu, pcCase
                                        };

                                        if (!_compatibilityChecker.Check(combo).IsCompatible)
                                        {
                                            continue;
                                        }

                                        var total = combo.Sum(p => p.Price);
                                        if (total < cheapestCompatibleTotal)
                                        {
                                            cheapestCompatibleTotal = total;
                                            cheapestCompatible = combo;
                                        }

                                        if (total <= budgetTl)
                                        {
                                            var score = ScoreCombination(combo, total, budgetTl, weights);
                                            if (score > bestWithinBudgetScore)
                                            {
                                                bestWithinBudgetScore = score;
                                                bestWithinBudget = combo;
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }

        var chosenParts = bestWithinBudget ?? cheapestCompatible ?? BuildPartialFallbackSelection(available, budgetTl, weights);
        if (chosenParts.Count == 0)
        {
            return ServiceResult<AiBuildRecommendation>.Fail("Mevcut stoktaki parçalarla uyumlu bir sistem kombinasyonu oluşturulamadı.");
        }

        var selectedIds = chosenParts.ToDictionary(p => p.Category, p => p.Id);
        var estimatedTotal = chosenParts.Sum(p => p.Price);
        var explanation = BuildTurkishExplanation(chosenParts, estimatedTotal, budgetTl, normalizedUseCase);

        return ServiceResult<AiBuildRecommendation>.Ok(new AiBuildRecommendation
        {
            SelectedPartIds = selectedIds,
            ExplanationTr = explanation,
            EstimatedTotalTl = estimatedTotal,
            IsOfflineFallback = true,
            StatusNoticeTr = OfflineStatusNotice,
            FallbackDiagnostic = diagnosticReason
        });
    }

    public ServiceResult<AiFaultTriageResult> TriageFault(
        DeviceType deviceType,
        string brandModel,
        string faultDescription,
        string? diagnosticReason = null)
    {
        if (string.IsNullOrWhiteSpace(faultDescription))
        {
            return ServiceResult<AiFaultTriageResult>.Fail("Analiz için arıza açıklaması boş olamaz.");
        }

        var text = faultDescription.ToLower(TrCulture);
        var deviceLabel = GetTurkishDeviceLabel(deviceType);
        var modelInfo = string.IsNullOrWhiteSpace(brandModel) ? deviceLabel : $"{brandModel.Trim()} ({deviceLabel})";

        var causes = new List<string>();
        var steps = new List<string>();
        var partsToCheck = new List<string>();

        if (ContainsAny(text, "açılmıyor", "güç", "power", "tetik", "kapanıyor", "elektrik", "hiç tepki"))
        {
            causes.Add("Güç kaynağı (PSU) veya şarj adaptörü çıkış voltajında düşüş / arıza.");
            causes.Add("Anakart güç besleme hattında (VRM / MOSFET) kısa devre veya koruma devresi kilidi.");
            steps.Add("PSU 12V/5V/3.3V çıkışlarını veya adaptör voltajını multimetre ile ölçün.");
            steps.Add("Anakart üzerindeki güç butonu tetik pinlerini ve 24-pin / 8-pin CPU güç bağlantılarını kontrol edin.");
            partsToCheck.Add("Güç Kaynağı (PSU) / Şarj Adaptörü");
            partsToCheck.Add("Anakart Güç Besleme Devresi (VRM)");
        }

        if (ContainsAny(text, "ekran", "görüntü", "monitör", "çizgi", "titreme", "kararma", "displayport", "hdmi", "gpu", "sürücü"))
        {
            causes.Add("Ekran kartı (GPU) bellek/çekirdek arızası veya bozuk grafik sürücüsü.");
            causes.Add("Görüntü kablosu, DisplayPort/HDMI portu veya panel T-Con sürücü kartı temassızlığı.");
            steps.Add("Farklı bir görüntü kablosu ve harici referans monitör ile görüntü çıkışını test edin.");
            steps.Add("DDU ile ekran kartı sürücüsünü temiz kurup FurMark/OCCT altında GPU kararlılığını izleyin.");
            partsToCheck.Add("Ekran Kartı (GPU)");
            partsToCheck.Add("Görüntü Portları / Panel Data Kablosu");
        }

        if (ContainsAny(text, "mavi ekran", "bsod", "memory", "ram", "bellek", "donuyor", "reset", "kilitlen"))
        {
            causes.Add("Arızalı RAM modülü veya uyumsuz XMP/EXPO bellek frekans profili.");
            causes.Add("Bozuk işletim sistemi sistem dosyaları veya eski BIOS sürümü.");
            steps.Add("BIOS'ta XMP/EXPO profilini varsayılana alıp MemTest86 ile bellek modüllerini tek tek test edin.");
            steps.Add("Windows Olay Görüntüleyicisi ve Minidump kayıtlarındaki hata kodunu doğrulayın.");
            partsToCheck.Add("Bellek Modülleri (RAM)");
            partsToCheck.Add("Anakart DIMM Yuvaları ve BIOS");
        }

        if (ContainsAny(text, "ısınıyor", "sıcaklık", "derece", "termal", "fan", "ses", "gürültü", "aşırı ısın"))
        {
            causes.Add("Kurumuş termal macun veya tozla tıkanmış soğutucu radyatör kanalları.");
            causes.Add("Rulmanı aşınmış veya devir kontrolü (PWM) bozulmuş soğutma fanı.");
            steps.Add("Soğutucu bloğu basınçlı hava ile temizleyip yüksek iletkenlikli yeni termal macun uygulayın.");
            steps.Add("Yük testi (Prime95 / Cinebench) altında CPU ve GPU çekirdek sıcaklıklarını kayıt altına alın.");
            partsToCheck.Add("İşlemci / Ekran Kartı Soğutucu Fanları");
            partsToCheck.Add("Termal Macun ve Termal Pedler");
        }

        if (ContainsAny(text, "yavaş", "disk", "%100", "ssd", "hdd", "sektör", "geç açıl", "depolama"))
        {
            causes.Add("Depolama biriminde (SSD/HDD) sağlık düşüşü, bozuk sektörler veya aşırı ısınma kaynaklı hız düşümü.");
            causes.Add("Arka planda yoğun disk G/Ç tüketen bozuk işletim sistemi servisi.");
            steps.Add("CrystalDiskInfo / S.M.A.R.T. verileriyle SSD/HDD sağlık yüzdesini ve okuma-yazma hatalarını inceleyin.");
            steps.Add("Gerekirse kullanıcı verilerini yedekleyip yeni NVMe/SATA SSD üzerine temiz kurulum gerçekleştirin.");
            partsToCheck.Add("SSD / HDD Depolama Birimi");
            partsToCheck.Add("M.2 / SATA Veri Bağlantı Yuvası");
        }

        if (ContainsAny(text, "şarj", "batarya", "pil", "soket", "adaptör", "usb-c", "type-c"))
        {
            causes.Add("Şarj giriş soketinde (DC-Jack / USB Type-C) lehim çatlağı veya şarj kontrol entegresi arızası.");
            causes.Add("Ömrünü tamamlamış veya hücre dengesi bozulmuş batarya paketi.");
            steps.Add("Şarj soketi giriş-çıkış bacaklarını mikroskop altında kontrol edip şarj entegresi beslemesini ölçün.");
            steps.Add("Batarya yıpranma oranını (wear level) ve adaptör akım değerini test cihazıyla doğrulayın.");
            partsToCheck.Add("Şarj Soketi ve Güç Kontrol Entegresi");
            partsToCheck.Add("Batarya ve Şarj Adaptörü");
        }

        if (ContainsAny(text, "sıvı", "su", "oksit", "kısa devre", "menteşe", "klavye", "kırık"))
        {
            causes.Add("Sıvı teması kaynaklı anakart oksitlenmesi veya mekanik kasa/menteşe/klavye hasarı.");
            steps.Add("Batarya bağlantısını derhal ayırıp anakartı izopropil alkol ve ultrasonik/mikroskop kontrolünden geçirin.");
            steps.Add("Hasarlı mekanik veya çevre birimi parçasının (klavye / menteşe / üst kasa) değişim maliyetini çıkarın.");
            partsToCheck.Add("Anakart Yüzey Hatları ve Konnektörler");
            partsToCheck.Add("Kasa / Menteşe / Klavye Donanımı");
        }

        if (causes.Count == 0)
        {
            causes.Add($"{modelInfo} üzerinde donanım bileşeni kaynaklı kararsızlık veya güç/bağlantı temassızlığı.");
            causes.Add("BIOS, sürücü veya işletim sistemi yapılandırma bozulması.");
            causes.Add("Soğutma veya güç besleme hattında yük altı performans kaybı.");

            steps.Add("Cihazın fiziksel bağlantılarını, portlarını ve güç besleme değerlerini ön kontrolden geçirin.");
            steps.Add("Donanım tanılama araçlarıyla RAM, depolama (S.M.A.R.T.) ve sıcaklık stres testlerini uygulayın.");
            steps.Add("BIOS ve temel yonga seti sürücülerini güncel sürüme yükseltip hatayı yeniden üretmeyi deneyin.");

            partsToCheck.Add("Anakart ve Güç Besleme Hattı");
            partsToCheck.Add("Bellek (RAM) ve Depolama Birimi");
            partsToCheck.Add("Soğutma Sistemi");
        }

        var distinctCauses = causes.Distinct().Take(4).ToList();
        var distinctSteps = steps.Distinct().Take(5).ToList();
        var distinctParts = partsToCheck.Distinct().Take(4).ToList();

        var summary =
            $"{modelInfo} cihazındaki arıza belirtileri doğrultusunda öncelikle {string.Join(", ", distinctParts.Take(2))} " +
            $"bileşenlerinin kontrol edilmesi ve standart donanım tanılama adımlarının uygulanması önerilir.";

        return ServiceResult<AiFaultTriageResult>.Ok(new AiFaultTriageResult
        {
            ProbableCausesTr = distinctCauses,
            DiagnosticStepsTr = distinctSteps,
            RecommendedPartsToCheckTr = distinctParts,
            SummaryTr = summary,
            IsOfflineFallback = true,
            StatusNoticeTr = OfflineStatusNotice,
            FallbackDiagnostic = diagnosticReason
        });
    }

    public ServiceResult<AiCustomerMessageDraft> GenerateCustomerMessage(
        string customerName,
        string deviceSummary,
        TicketStatus status,
        string? diagnosisNotes,
        decimal? estimatedOrFinalCost,
        string? diagnosticReason = null)
    {
        var politeName = string.IsNullOrWhiteSpace(customerName) ? "Değerli Müşterimiz" : $"Sayın {customerName.Trim()}";
        var deviceText = string.IsNullOrWhiteSpace(deviceSummary) ? "cihazınız" : $"'{deviceSummary.Trim()}' cihazınız";
        var costText = estimatedOrFinalCost.HasValue && estimatedOrFinalCost.Value > 0m
            ? $" Toplam servis tutarı: {estimatedOrFinalCost.Value:N2} TL."
            : string.Empty;

        var cleanNote = !string.IsNullOrWhiteSpace(diagnosisNotes) && diagnosisNotes.Trim() != "—"
            ? $" Teknik bilgi: {diagnosisNotes.Trim()}"
            : string.Empty;

        var message = status switch
        {
            TicketStatus.Received =>
                $"{politeName}, {deviceText} teknik servisimize teslim alınmıştır. Ön inceleme tamamlandığında tarafınıza bilgilendirme yapılacaktır. İyi günler dileriz. - PcBuilder Teknik Servis",

            TicketStatus.Diagnosing =>
                $"{politeName}, {deviceText} için teknik uzmanlarımız tarafından arıza tespiti yapılmaktadır.{cleanNote} Gelişmeler hakkında size bilgi vereceğiz. - PcBuilder Teknik Servis",

            TicketStatus.WaitingForPart =>
                $"{politeName}, {deviceText} onarımı için gerekli yedek parça tedarik sürecindedir.{cleanNote}{costText} Parça ulaştığında onarıma hemen devam edilecektir. - PcBuilder Teknik Servis",

            TicketStatus.Repairing =>
                $"{politeName}, {deviceText} onarım aşamasındadır.{cleanNote}{costText} İşlemler ve kalite kontrol testleri tamamlandığında size haber vereceğiz. - PcBuilder Teknik Servis",

            TicketStatus.Ready =>
                $"{politeName}, {deviceText} onarım ve test işlemleri başarıyla tamamlanmış olup teslime hazırdır.{costText} Mesai saatlerimiz içinde servisimizden teslim alabilirsiniz. - PcBuilder Teknik Servis",

            TicketStatus.Delivered =>
                $"{politeName}, {deviceText} servis işlemleri tamamlanarak tarafınıza teslim edilmiştir.{costText} Bizi tercih ettiğiniz için teşekkür eder, iyi günlerde kullanmanızı dileriz. - PcBuilder Teknik Servis",

            TicketStatus.Cancelled =>
                $"{politeName}, {deviceText} için açılan servis kaydınız talebiniz doğrultusunda iptal edilmiştir.{cleanNote} Cihazınızı servisimizden teslim alabilirsiniz. - PcBuilder Teknik Servis",

            _ =>
                $"{politeName}, {deviceText} servis durumu güncellenmiştir.{costText} Detaylı bilgi için bizimle iletişime geçebilirsiniz. - PcBuilder Teknik Servis"
        };

        return ServiceResult<AiCustomerMessageDraft>.Ok(new AiCustomerMessageDraft
        {
            MessageTr = message,
            IsOfflineFallback = true,
            StatusNoticeTr = OfflineStatusNotice,
            FallbackDiagnostic = diagnosticReason
        });
    }

    private static Dictionary<PartCategory, decimal> GetCategoryWeights(string useCase)
    {
        var lower = useCase.ToLower(TrCulture);

        if (lower.Contains("oyun"))
        {
            return new Dictionary<PartCategory, decimal>
            {
                [PartCategory.Gpu] = 0.37m,
                [PartCategory.Cpu] = 0.21m,
                [PartCategory.Motherboard] = 0.12m,
                [PartCategory.Ram] = 0.08m,
                [PartCategory.Storage] = 0.08m,
                [PartCategory.PowerSupply] = 0.08m,
                [PartCategory.PcCase] = 0.06m
            };
        }

        if (lower.Contains("ofis") || lower.Contains("günlük"))
        {
            return new Dictionary<PartCategory, decimal>
            {
                [PartCategory.Cpu] = 0.27m,
                [PartCategory.Gpu] = 0.18m,
                [PartCategory.Motherboard] = 0.15m,
                [PartCategory.Ram] = 0.12m,
                [PartCategory.Storage] = 0.11m,
                [PartCategory.PowerSupply] = 0.09m,
                [PartCategory.PcCase] = 0.08m
            };
        }

        if (lower.Contains("yazılım") || lower.Contains("render") || lower.Contains("iş"))
        {
            return new Dictionary<PartCategory, decimal>
            {
                [PartCategory.Cpu] = 0.28m,
                [PartCategory.Gpu] = 0.26m,
                [PartCategory.Motherboard] = 0.13m,
                [PartCategory.Ram] = 0.12m,
                [PartCategory.Storage] = 0.09m,
                [PartCategory.PowerSupply] = 0.07m,
                [PartCategory.PcCase] = 0.05m
            };
        }

        return new Dictionary<PartCategory, decimal>
        {
            [PartCategory.Gpu] = 0.30m,
            [PartCategory.Cpu] = 0.23m,
            [PartCategory.Motherboard] = 0.13m,
            [PartCategory.Ram] = 0.10m,
            [PartCategory.Storage] = 0.09m,
            [PartCategory.PowerSupply] = 0.08m,
            [PartCategory.PcCase] = 0.07m
        };
    }

    private static List<T> PickRepresentativeCandidates<T>(
        List<T> sortedByPrice,
        decimal targetCategoryBudget,
        int maxCount) where T : HardwarePart
    {
        if (sortedByPrice.Count <= maxCount)
        {
            return sortedByPrice;
        }

        var chosen = new List<T> { sortedByPrice[0] };

        foreach (var candidate in sortedByPrice.OrderBy(p => Math.Abs(p.Price - targetCategoryBudget)))
        {
            if (chosen.Count >= maxCount)
            {
                break;
            }

            if (chosen.All(c => c.Id != candidate.Id))
            {
                chosen.Add(candidate);
            }
        }

        return chosen;
    }

    private static decimal ScoreCombination(
        List<HardwarePart> combo,
        decimal total,
        decimal budgetTl,
        Dictionary<PartCategory, decimal> weights)
    {
        var utilizationRatio = total / budgetTl;
        decimal deviationPenalty = 0m;

        foreach (var part in combo)
        {
            var target = budgetTl * weights[part.Category];
            deviationPenalty += Math.Abs(part.Price - target) / budgetTl;
        }

        return (utilizationRatio * 100m) - (deviationPenalty * 35m);
    }

    private List<HardwarePart> BuildPartialFallbackSelection(
        List<HardwarePart> available,
        decimal budgetTl,
        Dictionary<PartCategory, decimal> weights)
    {
        var chosen = new List<HardwarePart>();
        foreach (var category in Enum.GetValues<PartCategory>())
        {
            var target = budgetTl * weights[category];
            var candidates = available
                .Where(p => p.Category == category)
                .OrderBy(p => Math.Abs(p.Price - target))
                .ToList();

            foreach (var candidate in candidates)
            {
                var trial = new List<HardwarePart>(chosen) { candidate };
                if (_compatibilityChecker.Check(trial).IsCompatible)
                {
                    chosen.Add(candidate);
                    break;
                }
            }
        }

        return chosen;
    }

    private static string BuildTurkishExplanation(
        List<HardwarePart> parts,
        decimal totalTl,
        decimal budgetTl,
        string useCase)
    {
        var cpu = parts.OfType<Cpu>().FirstOrDefault();
        var board = parts.OfType<Motherboard>().FirstOrDefault();
        var gpu = parts.OfType<Gpu>().FirstOrDefault();
        var ram = parts.OfType<Ram>().FirstOrDefault();
        var psu = parts.OfType<PowerSupply>().FirstOrDefault();

        var platformInfo = cpu is not null && board is not null && ram is not null
            ? $"{cpu.Socket} platformunda {cpu.Brand} {cpu.Name}, {board.Brand} {board.Name} ve {ram.CapacityGb}GB {ram.MemoryType} bellek"
            : "stoktaki uyumlu bileşenler";

        var gpuAndPsuInfo = gpu is not null && psu is not null
            ? $" {gpu.Brand} {gpu.Name} ekran kartı ve {psu.Wattage}W ({psu.EfficiencyRating}) güç kaynağıyla dengelenmiştir."
            : ".";

        var budgetSentence = totalTl <= budgetTl
            ? $"Toplam {totalTl:N2} ₺ maliyetle {budgetTl:N2} ₺ bütçe sınırının içinde kalınmıştır."
            : $"Stoktaki tam uyumlu en ekonomik kombinasyon {totalTl:N2} ₺ olup hedef {budgetTl:N2} ₺ bütçeye en yakın seçenektir.";

        return $"'{useCase}' kullanım amacı için {platformInfo} seçilmiş;{gpuAndPsuInfo} {budgetSentence}";
    }

    private static bool ContainsAny(string haystack, params string[] keywords)
    {
        foreach (var keyword in keywords)
        {
            if (haystack.Contains(keyword, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static string GetTurkishDeviceLabel(DeviceType deviceType) =>
        deviceType switch
        {
            DeviceType.Desktop => "Masaüstü Bilgisayar",
            DeviceType.Laptop => "Dizüstü Bilgisayar",
            DeviceType.Monitor => "Monitör",
            _ => "Cihaz"
        };
}
