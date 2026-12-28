using System.Linq.Expressions;
using PcBuilder.Entities.Common;

namespace PcBuilder.DataAccess.Repositories;

/// <summary>
/// Generic repository contract providing asynchronous CRUD and filtered query operations for domain entities.
/// </summary>
public interface IRepository<T> where T : BaseEntity
{
    Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<T?> GetByIdWithIncludesAsync(
        int id,
        CancellationToken cancellationToken = default,
        params Expression<Func<T, object?>>[] includes);

    Task<List<T>> GetAllAsync(bool includeInactive = false, CancellationToken cancellationToken = default);

    Task<List<T>> FindAsync(
        Expression<Func<T, bool>> predicate,
        bool includeInactive = false,
        CancellationToken cancellationToken = default);

    Task<List<T>> FindWithIncludesAsync(
        Expression<Func<T, bool>>? predicate = null,
        bool includeInactive = false,
        CancellationToken cancellationToken = default,
        params Expression<Func<T, object?>>[] includes);

    Task<bool> AnyAsync(
        Expression<Func<T, bool>> predicate,
        bool includeInactive = false,
        CancellationToken cancellationToken = default);

    Task<int> CountAsync(
        Expression<Func<T, bool>>? predicate = null,
        bool includeInactive = false,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Exposes a composable queryable (filtered to active records by default) for rich navigation includes.
    /// </summary>
    IQueryable<T> Query(bool includeInactive = false);

    Task AddAsync(T entity, CancellationToken cancellationToken = default);

    Task AddRangeAsync(IEnumerable<T> entities, CancellationToken cancellationToken = default);

    void Update(T entity);

    void SoftDelete(T entity);

    void HardDelete(T entity);
}
