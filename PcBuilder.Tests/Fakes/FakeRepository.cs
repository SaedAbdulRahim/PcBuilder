using System.Linq.Expressions;
using PcBuilder.DataAccess.Repositories;
using PcBuilder.Entities.Common;

namespace PcBuilder.Tests.Fakes;

/// <summary>
/// Lightweight in-memory repository implementation used to unit-test Business services deterministically.
/// </summary>
internal sealed class FakeRepository<T> : IRepository<T> where T : BaseEntity
{
    private readonly List<T> _items = new();
    private int _nextId = 1;

    public IReadOnlyList<T> Items => _items;

    public Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var match = _items.FirstOrDefault(e => e.Id == id);
        return Task.FromResult(match);
    }

    public Task<T?> GetByIdWithIncludesAsync(
        int id,
        CancellationToken cancellationToken = default,
        params Expression<Func<T, object?>>[] includes)
    {
        return GetByIdAsync(id, cancellationToken);
    }

    public Task<List<T>> GetAllAsync(bool includeInactive = false, CancellationToken cancellationToken = default)
    {
        var result = Query(includeInactive)
            .OrderByDescending(e => e.Id)
            .ToList();
        return Task.FromResult(result);
    }

    public Task<List<T>> FindAsync(
        Expression<Func<T, bool>> predicate,
        bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        var result = Query(includeInactive)
            .Where(predicate)
            .OrderByDescending(e => e.Id)
            .ToList();
        return Task.FromResult(result);
    }

    public Task<List<T>> FindWithIncludesAsync(
        Expression<Func<T, bool>>? predicate = null,
        bool includeInactive = false,
        CancellationToken cancellationToken = default,
        params Expression<Func<T, object?>>[] includes)
    {
        var query = Query(includeInactive);
        if (predicate is not null)
        {
            query = query.Where(predicate);
        }

        return Task.FromResult(query.OrderByDescending(e => e.Id).ToList());
    }

    public Task<bool> AnyAsync(
        Expression<Func<T, bool>> predicate,
        bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Query(includeInactive).Any(predicate));
    }

    public Task<int> CountAsync(
        Expression<Func<T, bool>>? predicate = null,
        bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        var query = Query(includeInactive);
        if (predicate is not null)
        {
            query = query.Where(predicate);
        }

        return Task.FromResult(query.Count());
    }

    public IQueryable<T> Query(bool includeInactive = false)
    {
        return includeInactive
            ? _items.AsQueryable()
            : _items.Where(e => e.IsActive).AsQueryable();
    }

    public Task AddAsync(T entity, CancellationToken cancellationToken = default)
    {
        if (entity.Id == 0)
        {
            entity.Id = _nextId++;
        }
        else if (entity.Id >= _nextId)
        {
            _nextId = entity.Id + 1;
        }

        _items.Add(entity);
        return Task.CompletedTask;
    }

    public async Task AddRangeAsync(IEnumerable<T> entities, CancellationToken cancellationToken = default)
    {
        foreach (var entity in entities)
        {
            await AddAsync(entity, cancellationToken);
        }
    }

    public void Update(T entity)
    {
        entity.MarkUpdated();
    }

    public void SoftDelete(T entity)
    {
        entity.SoftDelete();
    }

    public void HardDelete(T entity)
    {
        _items.Remove(entity);
    }
}
