using PcBuilder.DataAccess.Repositories;
using PcBuilder.DataAccess.UnitOfWork;
using PcBuilder.Entities.Common;
using PcBuilder.Entities.Entities;
using PcBuilder.Entities.Entities.Hardware;

namespace PcBuilder.Tests.Fakes;

/// <summary>
/// In-memory <see cref="IUnitOfWork"/> test double tracking transaction commits and rollbacks.
/// </summary>
internal sealed class FakeUnitOfWork : IUnitOfWork
{
    private readonly Dictionary<Type, object> _repositories = new();

    public bool HasActiveTransaction { get; private set; }
    public int CommittedTransactionsCount { get; private set; }
    public int RolledBackTransactionsCount { get; private set; }
    public int SaveChangesCallCount { get; private set; }

    public IRepository<Customer> Customers => Repository<Customer>();
    public IRepository<Technician> Technicians => Repository<Technician>();
    public IRepository<Device> Devices => Repository<Device>();
    public IRepository<RepairTicket> RepairTickets => Repository<RepairTicket>();
    public IRepository<TicketPart> TicketParts => Repository<TicketPart>();
    public IRepository<TicketStatusLog> TicketStatusLogs => Repository<TicketStatusLog>();
    public IRepository<HardwarePart> HardwareParts => Repository<HardwarePart>();
    public IRepository<SystemBuild> SystemBuilds => Repository<SystemBuild>();
    public IRepository<BuildItem> BuildItems => Repository<BuildItem>();

    public IRepository<T> Repository<T>() where T : BaseEntity
    {
        var type = typeof(T);
        if (_repositories.TryGetValue(type, out var existing))
        {
            return (IRepository<T>)existing;
        }

        var repo = new FakeRepository<T>();
        _repositories[type] = repo;
        return repo;
    }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveChangesCallCount++;
        return Task.FromResult(1);
    }

    public Task BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (HasActiveTransaction)
        {
            throw new InvalidOperationException("Transaction is already active.");
        }

        HasActiveTransaction = true;
        return Task.CompletedTask;
    }

    public Task CommitAsync(CancellationToken cancellationToken = default)
    {
        if (!HasActiveTransaction)
        {
            throw new InvalidOperationException("No active transaction to commit.");
        }

        SaveChangesCallCount++;
        CommittedTransactionsCount++;
        HasActiveTransaction = false;
        return Task.CompletedTask;
    }

    public Task RollbackAsync(CancellationToken cancellationToken = default)
    {
        if (HasActiveTransaction)
        {
            RolledBackTransactionsCount++;
            HasActiveTransaction = false;
        }

        return Task.CompletedTask;
    }

    public void Dispose()
    {
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
