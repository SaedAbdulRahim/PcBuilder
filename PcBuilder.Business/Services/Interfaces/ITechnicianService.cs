using PcBuilder.Business.Common;
using PcBuilder.Entities.Entities;

namespace PcBuilder.Business.Services.Interfaces;

/// <summary>
/// Manages technical service specialists.
/// </summary>
public interface ITechnicianService
{
    Task<ServiceResult<List<Technician>>> GetAllTechniciansAsync(CancellationToken cancellationToken = default);

    Task<ServiceResult<Technician>> GetTechnicianByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<ServiceResult<Technician>> CreateTechnicianAsync(Technician technician, CancellationToken cancellationToken = default);

    Task<ServiceResult<Technician>> UpdateTechnicianAsync(Technician technician, CancellationToken cancellationToken = default);

    Task<ServiceResult> DeleteTechnicianAsync(int technicianId, CancellationToken cancellationToken = default);
}
