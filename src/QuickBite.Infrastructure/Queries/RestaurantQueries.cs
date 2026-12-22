using Microsoft.EntityFrameworkCore;
using QuickBite.Application.Common;
using QuickBite.Application.Restaurants;
using QuickBite.Domain.Common;
using QuickBite.Infrastructure.Persistence;

namespace QuickBite.Infrastructure.Queries;

/// <summary>
/// Read-only restaurant screens. AsNoTracking (nothing will be saved) + Select projections
/// (only the needed columns, shaped straight into the DTO) = one lean SQL statement each.
/// </summary>
internal sealed class RestaurantQueries(QuickBiteDbContext db) : IRestaurantQueries
{
    public async Task<RestaurantResponse> GetAsync(int id, CancellationToken cancellationToken)
    {
        // US-03: the available-dish count is a sub-query inside the same SQL statement.
        RestaurantResponse? restaurant = await db.Restaurants
            .AsNoTracking()
            .Where(r => r.Id == id)
            .Select(r => new RestaurantResponse(
                r.Id,
                r.Name,
                r.City,
                r.IsOpen,
                r.JoinedAt,
                db.Dishes.Count(d => d.RestaurantId == r.Id && d.IsAvailable)))
            .FirstOrDefaultAsync(cancellationToken);

        return restaurant ?? throw new NotFoundException("Restaurant", id);
    }

    public Task<PagedResult<RestaurantSummary>> ListAsync(RestaurantListQuery query, CancellationToken cancellationToken)
    {
        var restaurants = db.Restaurants.AsNoTracking();

        // US-02 AC1: optional filters. Each "if" only adds a WHERE clause; nothing runs yet (deferred execution).
        if (!string.IsNullOrWhiteSpace(query.City))
        {
            string city = query.City.Trim();
            restaurants = restaurants.Where(r => EF.Functions.ILike(r.City, city)); // case-insensitive exact match
        }

        if (query.IsOpen is bool isOpen)
        {
            restaurants = restaurants.Where(r => r.IsOpen == isOpen);
        }

        // US-02 AC2: sort. Id is the tie-breaker so pages never overlap or skip rows.
        bool descending = query.SortDirection == SortDirection.Desc;
        restaurants = query.SortBy switch
        {
            RestaurantSortField.JoinedAt => descending
                ? restaurants.OrderByDescending(r => r.JoinedAt).ThenByDescending(r => r.Id)
                : restaurants.OrderBy(r => r.JoinedAt).ThenBy(r => r.Id),
            _ => descending
                ? restaurants.OrderByDescending(r => r.Name).ThenByDescending(r => r.Id)
                : restaurants.OrderBy(r => r.Name).ThenBy(r => r.Id)
        };

        // US-02 AC3: one page + totals.
        return restaurants
            .Select(r => new RestaurantSummary(r.Id, r.Name, r.City, r.IsOpen, r.JoinedAt))
            .ToPagedResultAsync(query.Page, query.PageSize, cancellationToken);
    }
}
