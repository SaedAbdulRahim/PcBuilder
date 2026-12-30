using PcBuilder.Business.Common;
using PcBuilder.Business.Services.Interfaces;
using PcBuilder.DataAccess.UnitOfWork;
using PcBuilder.Entities.Entities.Hardware;
using PcBuilder.Entities.Enums;

namespace PcBuilder.Business.Services;

/// <summary>
/// Implements hardware inventory management, low-stock queries, and encapsulated stock updates.
/// </summary>
public class PartService : IPartService
{
    private readonly IUnitOfWork _unitOfWork;

    public PartService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    }

    public async Task<ServiceResult<List<HardwarePart>>> GetAllPartsAsync(
        PartCategory? category = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var query = _unitOfWork.HardwareParts.Query();
            if (category.HasValue)
            {
                query = query.Where(p => p.Category == category.Value);
            }

            var parts = await query
                .OrderBy(p => p.Category)
                .ThenBy(p => p.Brand)
                .ThenBy(p => p.Name)
                .ToListSafeAsync(cancellationToken);

            return ServiceResult<List<HardwarePart>>.Ok(parts);
        }
        catch (Exception ex)
        {
            return ServiceResult<List<HardwarePart>>.Fail($"Donanım parçaları yüklenirken hata oluştu: {ex.Message}");
        }
    }

    public async Task<ServiceResult<List<HardwarePart>>> GetInStockPartsAsync(
        PartCategory? category = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var query = _unitOfWork.HardwareParts.Query().Where(p => p.StockQuantity > 0);
            if (category.HasValue)
            {
                query = query.Where(p => p.Category == category.Value);
            }

            var parts = await query
                .OrderBy(p => p.Category)
                .ThenBy(p => p.Brand)
                .ThenBy(p => p.Name)
                .ToListSafeAsync(cancellationToken);

            return ServiceResult<List<HardwarePart>>.Ok(parts);
        }
        catch (Exception ex)
        {
            return ServiceResult<List<HardwarePart>>.Fail($"Stoktaki parçalar yüklenirken hata oluştu: {ex.Message}");
        }
    }

    public async Task<ServiceResult<List<HardwarePart>>> GetLowStockPartsAsync(
        int threshold = 3,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var parts = await _unitOfWork.HardwareParts
                .Query()
                .Where(p => p.StockQuantity <= threshold)
                .OrderBy(p => p.StockQuantity)
                .ThenBy(p => p.Brand)
                .ToListSafeAsync(cancellationToken);

            return ServiceResult<List<HardwarePart>>.Ok(parts);
        }
        catch (Exception ex)
        {
            return ServiceResult<List<HardwarePart>>.Fail($"Kritik stok listesi alınırken hata oluştu: {ex.Message}");
        }
    }

    public async Task<ServiceResult<HardwarePart>> GetPartByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        try
        {
            var part = await _unitOfWork.HardwareParts.GetByIdAsync(id, cancellationToken);
            return part is null || !part.IsActive
                ? ServiceResult<HardwarePart>.Fail("Donanım parçası bulunamadı.")
                : ServiceResult<HardwarePart>.Ok(part);
        }
        catch (Exception ex)
        {
            return ServiceResult<HardwarePart>.Fail($"Parça bilgisi alınırken hata oluştu: {ex.Message}");
        }
    }

    public async Task<ServiceResult<HardwarePart>> CreatePartAsync(
        HardwarePart part,
        CancellationToken cancellationToken = default)
    {
        if (part is null)
        {
            return ServiceResult<HardwarePart>.Fail("Parça bilgisi boş olamaz.");
        }

        try
        {
            var brandLower = part.Brand.Trim().ToLowerInvariant();
            var nameLower = part.Name.Trim().ToLowerInvariant();

            var duplicateExists = await _unitOfWork.HardwareParts.AnyAsync(
                p => p.Brand.ToLower() == brandLower && p.Name.ToLower() == nameLower,
                includeInactive: true,
                cancellationToken: cancellationToken);

            if (duplicateExists)
            {
                return ServiceResult<HardwarePart>.Fail($"'{part.Brand} {part.Name}' isimli parça envanterde zaten mevcut.");
            }

            await _unitOfWork.HardwareParts.AddAsync(part, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return ServiceResult<HardwarePart>.Ok(part);
        }
        catch (ArgumentException ex)
        {
            return ServiceResult<HardwarePart>.Fail($"Geçersiz parça bilgisi: {ex.Message}");
        }
        catch (Exception ex)
        {
            return ServiceResult<HardwarePart>.Fail($"Parça kaydedilirken hata oluştu: {ex.Message}");
        }
    }

    public async Task<ServiceResult<HardwarePart>> UpdatePartAsync(
        HardwarePart part,
        int? targetStockQuantity = null,
        CancellationToken cancellationToken = default)
    {
        if (part is null)
        {
            return ServiceResult<HardwarePart>.Fail("Güncellenecek parça bilgisi boş olamaz.");
        }

        try
        {
            var existing = await _unitOfWork.HardwareParts.GetByIdAsync(part.Id, cancellationToken);
            if (existing is null || !existing.IsActive)
            {
                return ServiceResult<HardwarePart>.Fail("Güncellenecek donanım parçası bulunamadı.");
            }

            var brandLower = part.Brand.Trim().ToLowerInvariant();
            var nameLower = part.Name.Trim().ToLowerInvariant();

            var duplicateExists = await _unitOfWork.HardwareParts.AnyAsync(
                p => p.Id != part.Id && p.Brand.ToLower() == brandLower && p.Name.ToLower() == nameLower,
                includeInactive: true,
                cancellationToken: cancellationToken);

            if (duplicateExists)
            {
                return ServiceResult<HardwarePart>.Fail($"'{part.Brand} {part.Name}' isimli başka bir parça zaten mevcut.");
            }

            existing.Name = part.Name;
            existing.Brand = part.Brand;
            existing.Price = part.Price;
            CopySubclassSpecifications(source: part, target: existing);

            if (targetStockQuantity.HasValue)
            {
                if (targetStockQuantity.Value < 0)
                {
                    return ServiceResult<HardwarePart>.Fail("Stok miktarı negatif olamaz.");
                }

                var delta = targetStockQuantity.Value - existing.StockQuantity;
                if (delta > 0)
                {
                    existing.IncreaseStock(delta);
                }
                else if (delta < 0)
                {
                    existing.DecreaseStock(Math.Abs(delta));
                }
            }

            _unitOfWork.HardwareParts.Update(existing);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return ServiceResult<HardwarePart>.Ok(existing);
        }
        catch (InvalidOperationException ex)
        {
            return ServiceResult<HardwarePart>.Fail($"Stok güncellenemedi: {ex.Message}");
        }
        catch (ArgumentException ex)
        {
            return ServiceResult<HardwarePart>.Fail($"Geçersiz parça verisi: {ex.Message}");
        }
        catch (Exception ex)
        {
            return ServiceResult<HardwarePart>.Fail($"Parça güncellenirken hata oluştu: {ex.Message}");
        }
    }

    public async Task<ServiceResult> AdjustStockAsync(
        int partId,
        int quantityDelta,
        CancellationToken cancellationToken = default)
    {
        if (quantityDelta == 0)
        {
            return ServiceResult.Fail("Stok değişim miktarı sıfır olamaz.");
        }

        try
        {
            var part = await _unitOfWork.HardwareParts.GetByIdAsync(partId, cancellationToken);
            if (part is null || !part.IsActive)
            {
                return ServiceResult.Fail("Stok güncellenecek parça bulunamadı.");
            }

            if (quantityDelta > 0)
            {
                part.IncreaseStock(quantityDelta);
            }
            else
            {
                var decreaseAmount = Math.Abs(quantityDelta);
                if (part.StockQuantity < decreaseAmount)
                {
                    return ServiceResult.Fail(
                        $"Yetersiz stok: '{part.Brand} {part.Name}' için mevcut stok {part.StockQuantity}, düşülmek istenen {decreaseAmount}.");
                }

                part.DecreaseStock(decreaseAmount);
            }

            _unitOfWork.HardwareParts.Update(part);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return ServiceResult.Ok();
        }
        catch (Exception ex)
        {
            return ServiceResult.Fail($"Stok güncellenirken hata oluştu: {ex.Message}");
        }
    }

    public async Task<ServiceResult> DeletePartAsync(int partId, CancellationToken cancellationToken = default)
    {
        try
        {
            var part = await _unitOfWork.HardwareParts.GetByIdAsync(partId, cancellationToken);
            if (part is null || !part.IsActive)
            {
                return ServiceResult.Fail("Silinecek donanım parçası bulunamadı.");
            }

            _unitOfWork.HardwareParts.SoftDelete(part);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return ServiceResult.Ok();
        }
        catch (Exception ex)
        {
            return ServiceResult.Fail($"Parça silinirken hata oluştu: {ex.Message}");
        }
    }

    private static void CopySubclassSpecifications(HardwarePart source, HardwarePart target)
    {
        switch (source, target)
        {
            case (Cpu srcCpu, Cpu dstCpu):
                dstCpu.Socket = srcCpu.Socket;
                dstCpu.CoreCount = srcCpu.CoreCount;
                dstCpu.TdpWatts = srcCpu.TdpWatts;
                break;
            case (Gpu srcGpu, Gpu dstGpu):
                dstGpu.VramGb = srcGpu.VramGb;
                dstGpu.TdpWatts = srcGpu.TdpWatts;
                break;
            case (Motherboard srcBoard, Motherboard dstBoard):
                dstBoard.Socket = srcBoard.Socket;
                dstBoard.MemoryType = srcBoard.MemoryType;
                dstBoard.FormFactor = srcBoard.FormFactor;
                break;
            case (Ram srcRam, Ram dstRam):
                dstRam.CapacityGb = srcRam.CapacityGb;
                dstRam.MemoryType = srcRam.MemoryType;
                dstRam.SpeedMhz = srcRam.SpeedMhz;
                break;
            case (Storage srcStorage, Storage dstStorage):
                dstStorage.CapacityGb = srcStorage.CapacityGb;
                dstStorage.StorageType = srcStorage.StorageType;
                break;
            case (PowerSupply srcPsu, PowerSupply dstPsu):
                dstPsu.Wattage = srcPsu.Wattage;
                dstPsu.EfficiencyRating = srcPsu.EfficiencyRating;
                break;
            case (PcCase srcCase, PcCase dstCase):
                dstCase.SupportedFormFactors = srcCase.SupportedFormFactors;
                break;
        }
    }
}
