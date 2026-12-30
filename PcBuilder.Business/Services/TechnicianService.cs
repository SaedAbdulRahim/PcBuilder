using PcBuilder.Business.Common;
using PcBuilder.Business.Services.Interfaces;
using PcBuilder.DataAccess.UnitOfWork;
using PcBuilder.Entities.Entities;
using PcBuilder.Entities.Enums;

namespace PcBuilder.Business.Services;

/// <summary>
/// Implements CRUD operations for technical service specialists.
/// </summary>
public class TechnicianService : ITechnicianService
{
    private readonly IUnitOfWork _unitOfWork;

    public TechnicianService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    }

    public async Task<ServiceResult<List<Technician>>> GetAllTechniciansAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var technicians = await _unitOfWork.Technicians
                .Query()
                .OrderBy(t => t.FirstName)
                .ThenBy(t => t.LastName)
                .ToListSafeAsync(cancellationToken);

            return ServiceResult<List<Technician>>.Ok(technicians);
        }
        catch (Exception ex)
        {
            return ServiceResult<List<Technician>>.Fail($"Teknisyen listesi yüklenirken hata oluştu: {ex.Message}");
        }
    }

    public async Task<ServiceResult<Technician>> GetTechnicianByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        try
        {
            var technician = await _unitOfWork.Technicians.GetByIdAsync(id, cancellationToken);
            return technician is null || !technician.IsActive
                ? ServiceResult<Technician>.Fail("Teknisyen bulunamadı.")
                : ServiceResult<Technician>.Ok(technician);
        }
        catch (Exception ex)
        {
            return ServiceResult<Technician>.Fail($"Teknisyen bilgisi alınırken hata oluştu: {ex.Message}");
        }
    }

    public async Task<ServiceResult<Technician>> CreateTechnicianAsync(
        Technician technician,
        CancellationToken cancellationToken = default)
    {
        if (technician is null)
        {
            return ServiceResult<Technician>.Fail("Teknisyen bilgisi boş olamaz.");
        }

        try
        {
            if (!string.IsNullOrWhiteSpace(technician.Email))
            {
                var normalizedEmail = technician.Email.Trim().ToLowerInvariant();
                var emailExists = await _unitOfWork.Technicians.AnyAsync(
                    t => t.Email != null && t.Email.ToLower() == normalizedEmail,
                    includeInactive: true,
                    cancellationToken: cancellationToken);

                if (emailExists)
                {
                    return ServiceResult<Technician>.Fail("Bu e-posta adresi başka bir teknisyende kayıtlı.");
                }
            }

            await _unitOfWork.Technicians.AddAsync(technician, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return ServiceResult<Technician>.Ok(technician);
        }
        catch (ArgumentException ex)
        {
            return ServiceResult<Technician>.Fail($"Geçersiz teknisyen bilgisi: {ex.Message}");
        }
        catch (Exception ex)
        {
            return ServiceResult<Technician>.Fail($"Teknisyen kaydedilirken hata oluştu: {ex.Message}");
        }
    }

    public async Task<ServiceResult<Technician>> UpdateTechnicianAsync(
        Technician technician,
        CancellationToken cancellationToken = default)
    {
        if (technician is null)
        {
            return ServiceResult<Technician>.Fail("Güncellenecek teknisyen bilgisi boş olamaz.");
        }

        try
        {
            var existing = await _unitOfWork.Technicians.GetByIdAsync(technician.Id, cancellationToken);
            if (existing is null || !existing.IsActive)
            {
                return ServiceResult<Technician>.Fail("Güncellenecek teknisyen bulunamadı.");
            }

            existing.FirstName = technician.FirstName;
            existing.LastName = technician.LastName;
            existing.Phone = technician.Phone;
            existing.Email = technician.Email;
            existing.Specialty = technician.Specialty;

            _unitOfWork.Technicians.Update(existing);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return ServiceResult<Technician>.Ok(existing);
        }
        catch (ArgumentException ex)
        {
            return ServiceResult<Technician>.Fail($"Geçersiz teknisyen bilgisi: {ex.Message}");
        }
        catch (Exception ex)
        {
            return ServiceResult<Technician>.Fail($"Teknisyen güncellenirken hata oluştu: {ex.Message}");
        }
    }

    public async Task<ServiceResult> DeleteTechnicianAsync(int technicianId, CancellationToken cancellationToken = default)
    {
        try
        {
            var technician = await _unitOfWork.Technicians.GetByIdAsync(technicianId, cancellationToken);
            if (technician is null || !technician.IsActive)
            {
                return ServiceResult.Fail("Silinecek teknisyen bulunamadı.");
            }

            var hasActiveTickets = await _unitOfWork.RepairTickets.AnyAsync(
                t => t.TechnicianId == technicianId &&
                     t.Status != TicketStatus.Delivered &&
                     t.Status != TicketStatus.Cancelled,
                cancellationToken: cancellationToken);

            if (hasActiveTickets)
            {
                return ServiceResult.Fail("Üzerinde açık servis kaydı bulunan bir teknisyen silinemez.");
            }

            _unitOfWork.Technicians.SoftDelete(technician);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return ServiceResult.Ok();
        }
        catch (Exception ex)
        {
            return ServiceResult.Fail($"Teknisyen silinirken hata oluştu: {ex.Message}");
        }
    }
}
