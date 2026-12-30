using Microsoft.EntityFrameworkCore;
using PcBuilder.Business.Common;
using PcBuilder.Business.Services.Interfaces;
using PcBuilder.DataAccess.UnitOfWork;
using PcBuilder.Entities.Entities;
using PcBuilder.Entities.Enums;

namespace PcBuilder.Business.Services;

/// <summary>
/// Implements repair ticket lifecycle management, state-machine enforcement, automatic status audit logging,
/// and atomic hardware stock deduction/restoration inside <see cref="IUnitOfWork"/> transactions.
/// </summary>
public class TicketService : ITicketService
{
    private readonly IUnitOfWork _unitOfWork;

    public TicketService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    }

    public IReadOnlyDictionary<TicketStatus, string> StatusLabels => TicketStatusWorkflow.StatusLabels;

    public string GetStatusLabel(TicketStatus status) => TicketStatusWorkflow.GetStatusLabel(status);

    public IReadOnlyList<TicketStatus> GetAllowedTransitions(TicketStatus currentStatus) =>
        TicketStatusWorkflow.GetAllowedTransitions(currentStatus);

    public bool CanTransition(TicketStatus currentStatus, TicketStatus newStatus) =>
        TicketStatusWorkflow.CanTransition(currentStatus, newStatus);

    public async Task<ServiceResult<List<RepairTicket>>> GetAllTicketsAsync(
        TicketStatus? statusFilter = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var query = _unitOfWork.RepairTickets
                .Query()
                .Include(t => t.Device)
                    .ThenInclude(d => d.Customer)
                .Include(t => t.Technician)
                .Include(t => t.TicketParts)
                    .ThenInclude(tp => tp.HardwarePart)
                .AsQueryable();

            if (statusFilter.HasValue)
            {
                query = query.Where(t => t.Status == statusFilter.Value);
            }

            var tickets = await query
                .OrderByDescending(t => t.CreatedAt)
                .ThenByDescending(t => t.Id)
                .ToListSafeAsync(cancellationToken);

            return ServiceResult<List<RepairTicket>>.Ok(tickets);
        }
        catch (Exception ex)
        {
            return ServiceResult<List<RepairTicket>>.Fail($"Servis kayıtları yüklenirken hata oluştu: {ex.Message}");
        }
    }

    public async Task<ServiceResult<RepairTicket>> GetTicketByIdAsync(
        int ticketId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var ticket = await _unitOfWork.RepairTickets
                .Query()
                .Include(t => t.Device)
                    .ThenInclude(d => d.Customer)
                .Include(t => t.Technician)
                .Include(t => t.TicketParts)
                    .ThenInclude(tp => tp.HardwarePart)
                .Include(t => t.StatusLogs)
                .FirstOrDefaultSafeAsync(t => t.Id == ticketId, cancellationToken);

            if (ticket is null)
            {
                return ServiceResult<RepairTicket>.Fail("Servis kaydı bulunamadı.");
            }

            ticket.TicketParts = ticket.TicketParts.ToList();
            ticket.StatusLogs = ticket.StatusLogs
                .OrderByDescending(log => log.ChangedAt)
                .ThenByDescending(log => log.Id)
                .ToList();

            return ServiceResult<RepairTicket>.Ok(ticket);
        }
        catch (Exception ex)
        {
            return ServiceResult<RepairTicket>.Fail($"Servis kaydı detayı alınırken hata oluştu: {ex.Message}");
        }
    }

    public async Task<ServiceResult<List<TicketStatusLog>>> GetTicketHistoryAsync(
        int ticketId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var logs = await _unitOfWork.TicketStatusLogs.FindAsync(
                log => log.RepairTicketId == ticketId,
                cancellationToken: cancellationToken);

            var ordered = logs
                .OrderByDescending(log => log.ChangedAt)
                .ThenByDescending(log => log.Id)
                .ToList();

            return ServiceResult<List<TicketStatusLog>>.Ok(ordered);
        }
        catch (Exception ex)
        {
            return ServiceResult<List<TicketStatusLog>>.Fail($"Servis durum geçmişi alınırken hata oluştu: {ex.Message}");
        }
    }

    public async Task<ServiceResult<RepairTicket>> CreateTicketAsync(
        RepairTicket ticket,
        string? initialNote = null,
        CancellationToken cancellationToken = default)
    {
        if (ticket is null)
        {
            return ServiceResult<RepairTicket>.Fail("Servis kaydı bilgisi boş olamaz.");
        }

        try
        {
            var device = await _unitOfWork.Devices.GetByIdAsync(ticket.DeviceId, cancellationToken);
            if (device is null || !device.IsActive)
            {
                return ServiceResult<RepairTicket>.Fail("Servis kaydı açılacak cihaz bulunamadı.");
            }

            if (ticket.TechnicianId.HasValue)
            {
                var tech = await _unitOfWork.Technicians.GetByIdAsync(ticket.TechnicianId.Value, cancellationToken);
                if (tech is null || !tech.IsActive)
                {
                    return ServiceResult<RepairTicket>.Fail("Seçilen teknisyen bulunamadı.");
                }
            }

            await _unitOfWork.BeginTransactionAsync(cancellationToken);

            ticket.Status = TicketStatus.Received;
            await _unitOfWork.RepairTickets.AddAsync(ticket, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            var creationLog = new TicketStatusLog(
                ticket.Id,
                TicketStatus.Received,
                TicketStatus.Received,
                string.IsNullOrWhiteSpace(initialNote) ? "Servis kaydı oluşturuldu." : initialNote,
                DateTime.UtcNow);

            await _unitOfWork.TicketStatusLogs.AddAsync(creationLog, cancellationToken);
            await _unitOfWork.CommitAsync(cancellationToken);

            return ServiceResult<RepairTicket>.Ok(ticket);
        }
        catch (ArgumentException ex)
        {
            await _unitOfWork.RollbackAsync(cancellationToken);
            return ServiceResult<RepairTicket>.Fail($"Geçersiz servis kaydı bilgisi: {ex.Message}");
        }
        catch (Exception ex)
        {
            await _unitOfWork.RollbackAsync(cancellationToken);
            return ServiceResult<RepairTicket>.Fail($"Servis kaydı oluşturulurken hata oluştu: {ex.Message}");
        }
    }

    public async Task<ServiceResult<RepairTicket>> UpdateTicketDetailsAsync(
        int ticketId,
        int? technicianId,
        string faultDescription,
        string? diagnosisNotes,
        decimal estimatedCost,
        decimal? finalCost,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var ticket = await _unitOfWork.RepairTickets.GetByIdAsync(ticketId, cancellationToken);
            if (ticket is null || !ticket.IsActive)
            {
                return ServiceResult<RepairTicket>.Fail("Güncellenecek servis kaydı bulunamadı.");
            }

            if (TicketStatusWorkflow.IsTerminal(ticket.Status))
            {
                return ServiceResult<RepairTicket>.Fail(
                    $"'{GetStatusLabel(ticket.Status)}' durumundaki tamamlanmış veya iptal edilmiş bir servis kaydı düzenlenemez.");
            }

            if (technicianId.HasValue)
            {
                var tech = await _unitOfWork.Technicians.GetByIdAsync(technicianId.Value, cancellationToken);
                if (tech is null || !tech.IsActive)
                {
                    return ServiceResult<RepairTicket>.Fail("Atanmak istenen teknisyen bulunamadı.");
                }
            }

            ticket.TechnicianId = technicianId;
            ticket.FaultDescription = faultDescription;
            ticket.DiagnosisNotes = diagnosisNotes;
            ticket.EstimatedCost = estimatedCost;
            ticket.FinalCost = finalCost;

            _unitOfWork.RepairTickets.Update(ticket);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return ServiceResult<RepairTicket>.Ok(ticket);
        }
        catch (ArgumentException ex)
        {
            return ServiceResult<RepairTicket>.Fail($"Geçersiz servis kaydı verisi: {ex.Message}");
        }
        catch (Exception ex)
        {
            return ServiceResult<RepairTicket>.Fail($"Servis kaydı güncellenirken hata oluştu: {ex.Message}");
        }
    }

    public async Task<ServiceResult<RepairTicket>> UpdateTicketStatusAsync(
        int ticketId,
        TicketStatus newStatus,
        string? note = null,
        decimal? finalCost = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var ticket = await _unitOfWork.RepairTickets.GetByIdAsync(ticketId, cancellationToken);
            if (ticket is null || !ticket.IsActive)
            {
                return ServiceResult<RepairTicket>.Fail("Servis kaydı bulunamadı.");
            }

            var oldStatus = ticket.Status;
            var validation = TicketStatusWorkflow.ValidateTransition(oldStatus, newStatus);
            if (!validation.IsSuccess)
            {
                return ServiceResult<RepairTicket>.Fail(validation.ErrorMessage!);
            }

            await _unitOfWork.BeginTransactionAsync(cancellationToken);

            var auditNote = note;

            // If cancelling a ticket that consumed inventory parts, atomically restore stock.
            if (newStatus == TicketStatus.Cancelled)
            {
                var consumedParts = await _unitOfWork.TicketParts.FindAsync(
                    tp => tp.RepairTicketId == ticket.Id,
                    cancellationToken: cancellationToken);

                if (consumedParts.Count > 0)
                {
                    foreach (var consumed in consumedParts)
                    {
                        var hardwarePart = await _unitOfWork.HardwareParts.GetByIdAsync(
                            consumed.HardwarePartId,
                            cancellationToken);

                        if (hardwarePart is not null)
                        {
                            hardwarePart.IncreaseStock(consumed.Quantity);
                            _unitOfWork.HardwareParts.Update(hardwarePart);
                        }

                        _unitOfWork.TicketParts.HardDelete(consumed);
                    }

                    auditNote = string.IsNullOrWhiteSpace(auditNote)
                        ? "Kayıt iptal edildi; kullanılan parçalar stoğa iade edildi."
                        : $"{auditNote.Trim()} (Kullanılan parçalar stoğa iade edildi.)";
                }
            }

            ticket.Status = newStatus;

            if (finalCost.HasValue)
            {
                ticket.FinalCost = finalCost.Value;
            }

            if (newStatus is TicketStatus.Ready or TicketStatus.Delivered)
            {
                ticket.CompletedAt ??= DateTime.UtcNow;
                if (!ticket.FinalCost.HasValue)
                {
                    var usedParts = await _unitOfWork.TicketParts.FindAsync(
                        tp => tp.RepairTicketId == ticket.Id,
                        cancellationToken: cancellationToken);
                    var partsTotal = usedParts.Sum(tp => tp.LineTotal);
                    ticket.FinalCost = Math.Max(ticket.EstimatedCost, partsTotal);
                }
            }

            var statusLog = new TicketStatusLog(
                ticket.Id,
                oldStatus,
                newStatus,
                auditNote,
                DateTime.UtcNow);

            await _unitOfWork.TicketStatusLogs.AddAsync(statusLog, cancellationToken);
            _unitOfWork.RepairTickets.Update(ticket);

            await _unitOfWork.CommitAsync(cancellationToken);

            return ServiceResult<RepairTicket>.Ok(ticket);
        }
        catch (ArgumentException ex)
        {
            await _unitOfWork.RollbackAsync(cancellationToken);
            return ServiceResult<RepairTicket>.Fail($"Geçersiz durum güncelleme parametresi: {ex.Message}");
        }
        catch (Exception ex)
        {
            await _unitOfWork.RollbackAsync(cancellationToken);
            return ServiceResult<RepairTicket>.Fail($"Servis durumu güncellenirken hata oluştu: {ex.Message}");
        }
    }

    public async Task<ServiceResult<TicketPart>> AddPartToTicketAsync(
        int ticketId,
        int hardwarePartId,
        int quantity,
        CancellationToken cancellationToken = default)
    {
        if (quantity <= 0)
        {
            return ServiceResult<TicketPart>.Fail("Kullanılacak parça adedi sıfırdan büyük olmalıdır.");
        }

        try
        {
            await _unitOfWork.BeginTransactionAsync(cancellationToken);

            var ticket = await _unitOfWork.RepairTickets.GetByIdAsync(ticketId, cancellationToken);
            if (ticket is null || !ticket.IsActive)
            {
                await _unitOfWork.RollbackAsync(cancellationToken);
                return ServiceResult<TicketPart>.Fail("Parça eklenecek servis kaydı bulunamadı.");
            }

            if (TicketStatusWorkflow.IsTerminal(ticket.Status))
            {
                await _unitOfWork.RollbackAsync(cancellationToken);
                return ServiceResult<TicketPart>.Fail(
                    $"'{GetStatusLabel(ticket.Status)}' durumundaki kapanmış bir servis kaydına parça eklenemez.");
            }

            var part = await _unitOfWork.HardwareParts.GetByIdAsync(hardwarePartId, cancellationToken);
            if (part is null || !part.IsActive)
            {
                await _unitOfWork.RollbackAsync(cancellationToken);
                return ServiceResult<TicketPart>.Fail("Seçilen donanım parçası envanterde bulunamadı.");
            }

            if (part.StockQuantity < quantity)
            {
                await _unitOfWork.RollbackAsync(cancellationToken);
                return ServiceResult<TicketPart>.Fail(
                    $"Yetersiz stok! '{part.Brand} {part.Name}' için mevcut stok: {part.StockQuantity}, talep edilen: {quantity}.");
            }

            part.DecreaseStock(quantity);
            _unitOfWork.HardwareParts.Update(part);

            var ticketPart = new TicketPart(ticket.Id, part.Id, quantity, part.Price);
            await _unitOfWork.TicketParts.AddAsync(ticketPart, cancellationToken);

            await _unitOfWork.CommitAsync(cancellationToken);

            return ServiceResult<TicketPart>.Ok(ticketPart);
        }
        catch (InvalidOperationException ex)
        {
            await _unitOfWork.RollbackAsync(cancellationToken);
            return ServiceResult<TicketPart>.Fail($"Yetersiz stok nedeniyle parça eklenemedi: {ex.Message}");
        }
        catch (ArgumentException ex)
        {
            await _unitOfWork.RollbackAsync(cancellationToken);
            return ServiceResult<TicketPart>.Fail($"Geçersiz parça kullanım verisi: {ex.Message}");
        }
        catch (Exception ex)
        {
            await _unitOfWork.RollbackAsync(cancellationToken);
            return ServiceResult<TicketPart>.Fail($"Servis kaydına parça eklenirken hata oluştu: {ex.Message}");
        }
    }

    public async Task<ServiceResult> RemovePartFromTicketAsync(
        int ticketPartId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await _unitOfWork.BeginTransactionAsync(cancellationToken);

            var ticketPart = await _unitOfWork.TicketParts.GetByIdAsync(ticketPartId, cancellationToken);
            if (ticketPart is null || !ticketPart.IsActive)
            {
                await _unitOfWork.RollbackAsync(cancellationToken);
                return ServiceResult.Fail("Kaldırılacak servis parçası kaydı bulunamadı.");
            }

            var ticket = await _unitOfWork.RepairTickets.GetByIdAsync(ticketPart.RepairTicketId, cancellationToken);
            if (ticket is not null && TicketStatusWorkflow.IsTerminal(ticket.Status))
            {
                await _unitOfWork.RollbackAsync(cancellationToken);
                return ServiceResult.Fail(
                    $"'{GetStatusLabel(ticket.Status)}' durumundaki kapanmış bir servis kaydından parça çıkarılamaz.");
            }

            var part = await _unitOfWork.HardwareParts.GetByIdAsync(ticketPart.HardwarePartId, cancellationToken);
            if (part is not null)
            {
                part.IncreaseStock(ticketPart.Quantity);
                _unitOfWork.HardwareParts.Update(part);
            }

            _unitOfWork.TicketParts.HardDelete(ticketPart);
            await _unitOfWork.CommitAsync(cancellationToken);

            return ServiceResult.Ok();
        }
        catch (Exception ex)
        {
            await _unitOfWork.RollbackAsync(cancellationToken);
            return ServiceResult.Fail($"Parça servis kaydından çıkarılırken hata oluştu: {ex.Message}");
        }
    }
}
