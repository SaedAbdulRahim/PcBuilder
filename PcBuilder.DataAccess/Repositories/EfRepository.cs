using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using PcBuilder.DataAccess.Context;
using PcBuilder.Entities.Common;

namespace PcBuilder.DataAccess.Repositories;

/// <summary>
/// Entity Framework Core implementation of <see cref="IRepository{T}"/>.
/// </summary>
public class EfRepository<T> : IRepository<T> where T : BaseEntity
{
    protected readonly AppDbContext Context;
    protected readonly DbSet<T> DbSet;

    public EfRepository(AppDbContext context)
    {
        Context = context ?? throw new ArgumentNullException(nameof(context));
        DbSet = context.Set<T>();
    }

    public async Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await DbSet.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
    }

    public async Task<T?> GetByIdWithIncludesAsync(
        int id,
        CancellationToken cancellationToken = default,
        params Expression<Func<T, object?>>[] includes)
    {
        IQueryable<T> query = DbSet;
        foreach (var include in includes)
        {
            query = query.Include(include);
        }

        return await query.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
    }

    public async Task<List<T>> GetAllAsync(bool includeInactive = false, CancellationToken cancellationToken = default)
    {
        return await Query(includeInactive)
            .OrderByDescending(e => e.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<T>> FindAsync(
        Expression<Func<T, bool>> predicate,
        bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(predicate);

        return await Query(includeInactive)
            .Where(predicate)
            .OrderByDescending(e => e.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<T>> FindWithIncludesAsync(
        Expression<Func<T, bool>>? predicate = null,
        bool includeInactive = false,
        CancellationToken cancellationToken = default,
        params Expression<Func<T, object?>>[] includes)
    {
        var query = Query(includeInactive);

        foreach (var include in includes)
        {
            query = query.Include(include);
        }

        if (predicate is not null)
        {
            query = query.Where(predicate);
        }

        return await query
            .OrderByDescending(e => e.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> AnyAsync(
        Expression<Func<T, bool>> predicate,
        bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        return await Query(includeInactive).AnyAsync(predicate, cancellationToken);
    }

    public async Task<int> CountAsync(
        Expression<Func<T, bool>>? predicate = null,
        bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        var query = Query(includeInactive);
        if (predicate is not null)
        {
            query = query.Where(predicate);
        }

        return await query.CountAsync(cancellationToken);
    }

    public IQueryable<T> Query(bool includeInactive = false)
    {
        return includeInactive
            ? DbSet.AsQueryable()
            : DbSet.Where(e => e.IsActive);
    }

    public async Task AddAsync(T entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);
        await DbSet.AddAsync(entity, cancellationToken);
    }

    public async Task AddRangeAsync(IEnumerable<T> entities, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entities);
        await DbSet.AddRangeAsync(entities, cancellationToken);
    }

    public void Update(T entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        entity.MarkUpdated();
        DbSet.Update(entity);
    }

    public void SoftDelete(T entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        entity.SoftDelete();
        DbSet.Update(entity);
    }

    public void HardDelete(T entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        DbSet.Remove(entity);
    }
}
