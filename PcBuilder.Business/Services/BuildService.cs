using Microsoft.EntityFrameworkCore;
using PcBuilder.Business.Common;
using PcBuilder.Business.Compatibility;
using PcBuilder.Business.Services.Interfaces;
using PcBuilder.DataAccess.UnitOfWork;
using PcBuilder.Entities.Entities;
using PcBuilder.Entities.Entities.Hardware;

namespace PcBuilder.Business.Services;

/// <summary>
/// Implements custom PC configuration building, live compatibility checks, total TL calculation, and build persistence.
/// </summary>
public class BuildService : IBuildService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICompatibilityChecker _compatibilityChecker;

    public BuildService(IUnitOfWork unitOfWork, ICompatibilityChecker compatibilityChecker)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _compatibilityChecker = compatibilityChecker ?? throw new ArgumentNullException(nameof(compatibilityChecker));
    }

    public CompatibilityResult CheckCompatibility(IEnumerable<HardwarePart> selectedParts)
    {
        ArgumentNullException.ThrowIfNull(selectedParts);
        return _compatibilityChecker.Check(selectedParts);
    }

    public decimal CalculateTotalPrice(IEnumerable<HardwarePart> selectedParts)
    {
        ArgumentNullException.ThrowIfNull(selectedParts);
        return selectedParts
            .Where(part => part is not null)
            .Sum(part => part.Price);
    }

    public async Task<ServiceResult<List<SystemBuild>>> GetAllBuildsAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var builds = await _unitOfWork.SystemBuilds
                .Query()
                .Include(b => b.Customer)
                .Include(b => b.BuildItems)
                    .ThenInclude(bi => bi.HardwarePart)
                .OrderByDescending(b => b.CreatedAt)
                .ThenByDescending(b => b.Id)
                .ToListSafeAsync(cancellationToken);

            return ServiceResult<List<SystemBuild>>.Ok(builds);
        }
        catch (Exception ex)
        {
            return ServiceResult<List<SystemBuild>>.Fail($"Kayıtlı sistemler yüklenirken hata oluştu: {ex.Message}");
        }
    }

    public async Task<ServiceResult<SystemBuild>> GetBuildByIdAsync(
        int buildId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var build = await _unitOfWork.SystemBuilds
                .Query()
                .Include(b => b.Customer)
                .Include(b => b.BuildItems)
                    .ThenInclude(bi => bi.HardwarePart)
                .FirstOrDefaultSafeAsync(b => b.Id == buildId, cancellationToken);

            return build is null
                ? ServiceResult<SystemBuild>.Fail("Kayıtlı sistem bulunamadı.")
                : ServiceResult<SystemBuild>.Ok(build);
        }
        catch (Exception ex)
        {
            return ServiceResult<SystemBuild>.Fail($"Sistem detayları alınırken hata oluştu: {ex.Message}");
        }
    }

    public async Task<ServiceResult<SystemBuild>> SaveBuildAsync(
        string buildName,
        IReadOnlyCollection<HardwarePart> selectedParts,
        int? customerId = null,
        bool isAiGenerated = false,
        string? notes = null,
        bool allowIncompatible = false,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(buildName))
        {
            return ServiceResult<SystemBuild>.Fail("Sistem adı boş bırakılamaz.");
        }

        if (selectedParts is null)
        {
            return ServiceResult<SystemBuild>.Fail("Sistem için en az bir donanım parçası seçilmelidir.");
        }

        var parts = selectedParts.Where(p => p is not null).ToArray();
        if (parts.Length == 0)
        {
            return ServiceResult<SystemBuild>.Fail("Sistem için en az bir donanım parçası seçilmelidir.");
        }

        var compatibility = _compatibilityChecker.Check(parts);
        if (!compatibility.IsCompatible && !allowIncompatible)
        {
            return ServiceResult<SystemBuild>.ValidationFail(
                compatibility.Errors.Select(e => e.Message),
                "Seçilen parçalar arasında donanım uyumsuzluğu bulunduğu için sistem kaydedilemedi.");
        }

        try
        {
            if (customerId.HasValue)
            {
                var customer = await _unitOfWork.Customers.GetByIdAsync(customerId.Value, cancellationToken);
                if (customer is null || !customer.IsActive)
                {
                    return ServiceResult<SystemBuild>.Fail("Seçilen müşteri kaydı bulunamadı.");
                }
            }

            var build = new SystemBuild(buildName.Trim(), customerId, isAiGenerated, notes);
            foreach (var part in parts)
            {
                build.BuildItems.Add(new BuildItem
                {
                    HardwarePartId = part.Id,
                    Quantity = 1,
                    UnitPrice = part.Price
                });
            }

            build.RecalculateTotalPrice();

            await _unitOfWork.SystemBuilds.AddAsync(build, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return ServiceResult<SystemBuild>.Ok(build);
        }
        catch (ArgumentException ex)
        {
            return ServiceResult<SystemBuild>.Fail($"Geçersiz sistem bilgisi: {ex.Message}");
        }
        catch (Exception ex)
        {
            return ServiceResult<SystemBuild>.Fail($"Sistem kaydedilirken hata oluştu: {ex.Message}");
        }
    }

    public async Task<ServiceResult> DeleteBuildAsync(int buildId, CancellationToken cancellationToken = default)
    {
        try
        {
            var build = await _unitOfWork.SystemBuilds.GetByIdAsync(buildId, cancellationToken);
            if (build is null || !build.IsActive)
            {
                return ServiceResult.Fail("Silinecek sistem kaydı bulunamadı.");
            }

            _unitOfWork.SystemBuilds.SoftDelete(build);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return ServiceResult.Ok();
        }
        catch (Exception ex)
        {
            return ServiceResult.Fail($"Sistem kaydı silinirken hata oluştu: {ex.Message}");
        }
    }
}
