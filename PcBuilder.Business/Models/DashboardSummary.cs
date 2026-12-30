using PcBuilder.Entities.Entities;
using PcBuilder.Entities.Enums;

namespace PcBuilder.Business.Models;

/// <summary>
/// Aggregated KPI metrics, ticket status distribution, and recent activity for the main dashboard view.
/// </summary>
public class DashboardSummary
{
    public int OpenTicketsCount { get; init; }

    public int ReadyTicketsCount { get; init; }

    public int TotalCustomersCount { get; init; }

    public int LowStockPartsCount { get; init; }

    public IReadOnlyDictionary<TicketStatus, int> TicketCountsByStatus { get; init; } =
        new Dictionary<TicketStatus, int>();

    public IReadOnlyList<RepairTicket> RecentTickets { get; init; } = Array.Empty<RepairTicket>();
}
