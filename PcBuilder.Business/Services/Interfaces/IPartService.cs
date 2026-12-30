using PcBuilder.Business.Common;
using PcBuilder.Entities.Entities.Hardware;
using PcBuilder.Entities.Enums;

namespace PcBuilder.Business.Services.Interfaces;

/// <summary>
/// Manages hardware parts inventory, category filtering, low-stock alerts, and encapsulated stock adjustments.
/// </summary>
public interface IPartService
{
    Task<ServiceResult<List<HardwarePart>>> GetAllPartsAsync(
        PartCategory? category = null,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<List<HardwarePart>>> GetInStockPartsAsync(
        PartCategory? category = null,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<List<HardwarePart>>> GetLowStockPartsAsync(
        int threshold = 3,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<HardwarePart>> GetPartByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<ServiceResult<HardwarePart>> CreatePartAsync(HardwarePart part, CancellationToken cancellationToken = default);

    Task<ServiceResult<HardwarePart>> UpdatePartAsync(
        HardwarePart part,
        int? targetStockQuantity = null,
        CancellationToken cancellationToken = default);

    Task<ServiceResult> AdjustStockAsync(
        int partId,
        int quantityDelta,
        CancellationToken cancellationToken = default);

    Task<ServiceResult> DeletePartAsync(int partId, CancellationToken cancellationToken = default);
}
