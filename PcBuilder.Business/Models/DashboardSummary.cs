using PcBuilder.Entities.Entities;

namespace PcBuilder.Business.Models;

/// <summary>
/// Aggregated KPI metrics and recent activity for the main dashboard view.
/// </summary>
public class DashboardSummary
{
    public int OpenTicketsCount { get; init; }

    public int ReadyTicketsCount { get; init; }

    public int TotalCustomersCount { get; init; }

    public int LowStockPartsCount { get; init; }

    public IReadOnlyList<RepairTicket> RecentTickets { get; init; } = Array.Empty<RepairTicket>();
}
