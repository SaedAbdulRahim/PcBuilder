using PcBuilder.Business.Common;
using PcBuilder.Entities.Entities;
using PcBuilder.Entities.Enums;

namespace PcBuilder.Business.Services.Interfaces;

/// <summary>
/// Manages repair tickets, enforcing valid status transitions, automatic audit logging, and atomic part inventory deduction.
/// </summary>
public interface ITicketService
{
    IReadOnlyDictionary<TicketStatus, string> StatusLabels { get; }

    string GetStatusLabel(TicketStatus status);

    IReadOnlyList<TicketStatus> GetAllowedTransitions(TicketStatus currentStatus);

    bool CanTransition(TicketStatus currentStatus, TicketStatus newStatus);

    Task<ServiceResult<List<RepairTicket>>> GetAllTicketsAsync(
        TicketStatus? statusFilter = null,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<RepairTicket>> GetTicketByIdAsync(int ticketId, CancellationToken cancellationToken = default);

    Task<ServiceResult<List<TicketStatusLog>>> GetTicketHistoryAsync(
        int ticketId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<RepairTicket>> CreateTicketAsync(
        RepairTicket ticket,
        string? initialNote = null,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<RepairTicket>> UpdateTicketDetailsAsync(
        int ticketId,
        int? technicianId,
        string faultDescription,
        string? diagnosisNotes,
        decimal estimatedCost,
        decimal? finalCost,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<RepairTicket>> UpdateTicketStatusAsync(
        int ticketId,
        TicketStatus newStatus,
        string? note = null,
        decimal? finalCost = null,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<TicketPart>> AddPartToTicketAsync(
        int ticketId,
        int hardwarePartId,
        int quantity,
        CancellationToken cancellationToken = default);

    Task<ServiceResult> RemovePartFromTicketAsync(
        int ticketPartId,
        CancellationToken cancellationToken = default);
}
