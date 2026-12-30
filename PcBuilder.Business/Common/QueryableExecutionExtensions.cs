using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace PcBuilder.Business.Common;

/// <summary>
/// Executes EF Core async query operators when backed by an async EF provider,
/// while seamlessly falling back to in-memory LINQ evaluation during unit testing.
/// </summary>
internal static class QueryableExecutionExtensions
{
    public static Task<List<T>> ToListSafeAsync<T>(
        this IQueryable<T> source,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);

        return source is IAsyncEnumerable<T>
            ? source.ToListAsync(cancellationToken)
            : Task.FromResult(source.ToList());
    }

    public static Task<T?> FirstOrDefaultSafeAsync<T>(
        this IQueryable<T> source,
        Expression<Func<T, bool>> predicate,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(predicate);

        return source is IAsyncEnumerable<T>
            ? source.FirstOrDefaultAsync(predicate, cancellationToken)
            : Task.FromResult(source.FirstOrDefault(predicate));
    }
}
