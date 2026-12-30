using Microsoft.EntityFrameworkCore;
using PcBuilder.Business.Common;
using PcBuilder.Business.Models;
using PcBuilder.Business.Services.Interfaces;
using PcBuilder.DataAccess.UnitOfWork;
using PcBuilder.Entities.Enums;

namespace PcBuilder.Business.Services;

/// <summary>
/// Computes dashboard KPI counters and fetches the latest repair tickets.
/// </summary>
public class DashboardService : IDashboardService
{
    private readonly IUnitOfWork _unitOfWork;

    public DashboardService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    }

    public async Task<ServiceResult<DashboardSummary>> GetDashboardSummaryAsync(
        int recentTicketLimit = 10,
        int lowStockThreshold = 3,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var openTicketsCount = await _unitOfWork.RepairTickets.CountAsync(
                t => t.Status != TicketStatus.Ready &&
                     t.Status != TicketStatus.Delivered &&
                     t.Status != TicketStatus.Cancelled,
                cancellationToken: cancellationToken);

            var readyTicketsCount = await _unitOfWork.RepairTickets.CountAsync(
                t => t.Status == TicketStatus.Ready,
                cancellationToken: cancellationToken);

            var totalCustomersCount = await _unitOfWork.Customers.CountAsync(
                cancellationToken: cancellationToken);

            var lowStockPartsCount = await _unitOfWork.HardwareParts.CountAsync(
                p => p.StockQuantity <= lowStockThreshold,
                cancellationToken: cancellationToken);

            var limit = recentTicketLimit <= 0 ? 10 : recentTicketLimit;
            var recentTickets = await _unitOfWork.RepairTickets
                .Query()
                .Include(t => t.Device)
                    .ThenInclude(d => d.Customer)
                .Include(t => t.Technician)
                .OrderByDescending(t => t.CreatedAt)
                .ThenByDescending(t => t.Id)
                .Take(limit)
                .ToListSafeAsync(cancellationToken);

            var summary = new DashboardSummary
            {
                OpenTicketsCount = openTicketsCount,
                ReadyTicketsCount = readyTicketsCount,
                TotalCustomersCount = totalCustomersCount,
                LowStockPartsCount = lowStockPartsCount,
                RecentTickets = recentTickets
            };

            return ServiceResult<DashboardSummary>.Ok(summary);
        }
        catch (Exception ex)
        {
            return ServiceResult<DashboardSummary>.Fail($"Gösterge paneli verileri yüklenirken hata oluştu: {ex.Message}");
        }
    }
}
