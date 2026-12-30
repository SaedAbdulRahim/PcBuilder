using PcBuilder.Business.Common;
using PcBuilder.Business.Models;

namespace PcBuilder.Business.Services.Interfaces;

/// <summary>
/// Provides aggregated KPI counters and recent repair ticket activity for the application dashboard.
/// </summary>
public interface IDashboardService
{
    Task<ServiceResult<DashboardSummary>> GetDashboardSummaryAsync(
        int recentTicketLimit = 10,
        int lowStockThreshold = 3,
        CancellationToken cancellationToken = default);
}
