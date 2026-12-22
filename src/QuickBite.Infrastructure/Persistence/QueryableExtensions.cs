using Microsoft.EntityFrameworkCore;
using QuickBite.Application.Common;

namespace QuickBite.Infrastructure.Persistence;

public static class QueryableExtensions
{
    /// <summary>
    /// Turns any query into one page. Runs exactly two SQL statements: a COUNT for the totals, and the
    /// query itself with OFFSET/LIMIT. Because it works on IQueryable, the filtering, sorting and paging all
    /// happen inside PostgreSQL; only one page of rows ever travels to the app.
    /// The query MUST already be sorted, otherwise "page 2" is not well defined.
    /// </summary>
    public static async Task<PagedResult<T>> ToPagedResultAsync<T>(
        this IQueryable<T> query,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(page, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);

        int totalCount = await query.CountAsync(cancellationToken);
        List<T> items = totalCount == 0
            ? []
            : await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);

        int totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
        return new PagedResult<T>(items, page, pageSize, totalCount, totalPages);
    }
}
