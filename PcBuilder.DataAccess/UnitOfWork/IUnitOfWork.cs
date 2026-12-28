using PcBuilder.DataAccess.Repositories;
using PcBuilder.Entities.Common;
using PcBuilder.Entities.Entities;
using PcBuilder.Entities.Entities.Hardware;

namespace PcBuilder.DataAccess.UnitOfWork;

/// <summary>
/// Coordinates repositories and database transactions across a single unit of work.
/// </summary>
public interface IUnitOfWork : IAsyncDisposable, IDisposable
{
    IRepository<Customer> Customers { get; }
    IRepository<Technician> Technicians { get; }
    IRepository<Device> Devices { get; }
    IRepository<RepairTicket> RepairTickets { get; }
    IRepository<TicketPart> TicketParts { get; }
    IRepository<TicketStatusLog> TicketStatusLogs { get; }
    IRepository<HardwarePart> HardwareParts { get; }
    IRepository<SystemBuild> SystemBuilds { get; }
    IRepository<BuildItem> BuildItems { get; }

    IRepository<T> Repository<T>() where T : BaseEntity;

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    Task BeginTransactionAsync(CancellationToken cancellationToken = default);

    Task CommitAsync(CancellationToken cancellationToken = default);

    Task RollbackAsync(CancellationToken cancellationToken = default);
}
