using Microsoft.EntityFrameworkCore.Storage;
using PcBuilder.DataAccess.Context;
using PcBuilder.DataAccess.Repositories;
using PcBuilder.Entities.Common;
using PcBuilder.Entities.Entities;
using PcBuilder.Entities.Entities.Hardware;

namespace PcBuilder.DataAccess.UnitOfWork;

/// <summary>
/// EF Core implementation of <see cref="IUnitOfWork"/> supporting atomic multi-step transactions.
/// </summary>
public class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _context;
    private readonly Dictionary<Type, object> _repositories = new();
    private IDbContextTransaction? _currentTransaction;
    private bool _disposed;

    public UnitOfWork(AppDbContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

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

        var repository = new EfRepository<T>(_context);
        _repositories[type] = repository;
        return repository;
    }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return _context.SaveChangesAsync(cancellationToken);
    }

    public async Task BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_currentTransaction is not null)
        {
            throw new InvalidOperationException("A database transaction is already active on this UnitOfWork.");
        }

        _currentTransaction = await _context.Database.BeginTransactionAsync(cancellationToken);
    }

    public async Task CommitAsync(CancellationToken cancellationToken = default)
    {
        if (_currentTransaction is null)
        {
            throw new InvalidOperationException("No active transaction to commit.");
        }

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
            await _currentTransaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await RollbackAsync(cancellationToken);
            throw;
        }
        finally
        {
            await DisposeTransactionAsync();
        }
    }

    public async Task RollbackAsync(CancellationToken cancellationToken = default)
    {
        if (_currentTransaction is null)
        {
            return;
        }

        try
        {
            await _currentTransaction.RollbackAsync(cancellationToken);
        }
        finally
        {
            await DisposeTransactionAsync();
        }
    }

    private async Task DisposeTransactionAsync()
    {
        if (_currentTransaction is not null)
        {
            await _currentTransaction.DisposeAsync();
            _currentTransaction = null;
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _currentTransaction?.Dispose();
        _currentTransaction = null;
        _context.Dispose();
        _disposed = true;
        GC.SuppressFinalize(this);
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        await DisposeTransactionAsync();
        await _context.DisposeAsync();
        _disposed = true;
        GC.SuppressFinalize(this);
    }
}
