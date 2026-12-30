using PcBuilder.Business.Common;
using PcBuilder.Entities.Entities.Hardware;
using PcBuilder.Entities.Enums;

namespace PcBuilder.Business.AI;

/// <summary>
/// Provides AI-assisted PC build recommendations, technical service fault triage, and customer SMS/WhatsApp drafts
/// with automatic offline fallback.
/// </summary>
public interface IAiService
{
    Task<ServiceResult<AiBuildRecommendation>> RecommendBuildAsync(
        decimal budgetTl,
        string useCase,
        IReadOnlyList<HardwarePart> inStockParts,
        CancellationToken ct = default);

    Task<ServiceResult<AiFaultTriageResult>> TriageFaultAsync(
        DeviceType deviceType,
        string brandModel,
        string faultDescription,
        CancellationToken ct = default);

    Task<ServiceResult<AiCustomerMessageDraft>> GenerateCustomerMessageAsync(
        string customerName,
        string deviceSummary,
        TicketStatus status,
        string? diagnosisNotes,
        decimal? estimatedOrFinalCost,
        CancellationToken ct = default);
}
