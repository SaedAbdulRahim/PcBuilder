using Microsoft.EntityFrameworkCore;
using PcBuilder.Business.Common;
using PcBuilder.Business.Models;
using PcBuilder.Business.Services.Interfaces;
using PcBuilder.DataAccess.UnitOfWork;
using PcBuilder.Entities.Enums;

namespace PcBuilder.Business.Services;

/// <summary>
/// Computes dashboard KPI counters, status distribution for <c>ChartControl</c>, and fetches the latest repair tickets.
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
            var allStatuses = await _unitOfWork.RepairTickets
                .Query()
                .Select(t => t.Status)
                .ToListSafeAsync(cancellationToken);

            var countsByStatus = Enum.GetValues<TicketStatus>()
                .ToDictionary(s => s, s => allStatuses.Count(ts => ts == s));

            var openTicketsCount = allStatuses.Count(
                s => s != TicketStatus.Ready &&
                     s != TicketStatus.Delivered &&
                     s != TicketStatus.Cancelled);

            var readyTicketsCount = countsByStatus.GetValueOrDefault(TicketStatus.Ready, 0);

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
                TicketCountsByStatus = countsByStatus,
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
