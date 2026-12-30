using PcBuilder.Business.Common;
using PcBuilder.Business.Compatibility;
using PcBuilder.Entities.Entities;
using PcBuilder.Entities.Entities.Hardware;

namespace PcBuilder.Business.Services.Interfaces;

/// <summary>
/// Manages custom PC system builds, live price calculation, and Strategy Pattern hardware compatibility validation.
/// </summary>
public interface IBuildService
{
    CompatibilityResult CheckCompatibility(IEnumerable<HardwarePart> selectedParts);

    decimal CalculateTotalPrice(IEnumerable<HardwarePart> selectedParts);

    Task<ServiceResult<List<SystemBuild>>> GetAllBuildsAsync(CancellationToken cancellationToken = default);

    Task<ServiceResult<SystemBuild>> GetBuildByIdAsync(int buildId, CancellationToken cancellationToken = default);

    Task<ServiceResult<SystemBuild>> SaveBuildAsync(
        string buildName,
        IReadOnlyCollection<HardwarePart> selectedParts,
        int? customerId = null,
        bool isAiGenerated = false,
        string? notes = null,
        bool allowIncompatible = false,
        CancellationToken cancellationToken = default);

    Task<ServiceResult> DeleteBuildAsync(int buildId, CancellationToken cancellationToken = default);
}
