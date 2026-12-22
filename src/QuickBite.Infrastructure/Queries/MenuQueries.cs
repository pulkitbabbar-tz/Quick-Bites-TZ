using Microsoft.EntityFrameworkCore;
using QuickBite.Application.Common;
using QuickBite.Application.Menu;
using QuickBite.Domain.Common;
using QuickBite.Domain.Restaurants;
using QuickBite.Infrastructure.Persistence;

namespace QuickBite.Infrastructure.Queries;

internal sealed class MenuQueries(QuickBiteDbContext db) : IMenuQueries
{
    public async Task<DishResponse> GetDishAsync(int restaurantId, int dishId, CancellationToken cancellationToken)
    {
        DishResponse? dish = await db.Dishes
            .AsNoTracking()
            .Where(d => d.Id == dishId && d.RestaurantId == restaurantId)
            .Select(ToResponse)
            .FirstOrDefaultAsync(cancellationToken);

        return dish ?? throw new NotFoundException("Dish", dishId);
    }

    public async Task<PagedResult<DishResponse>> ListAsync(int restaurantId, MenuQuery query, CancellationToken cancellationToken)
    {
        // US-08 AC4: an unknown restaurant is a 404, not an empty menu.
        if (!await db.Restaurants.AnyAsync(r => r.Id == restaurantId, cancellationToken))
        {
            throw new NotFoundException("Restaurant", restaurantId);
        }

        var dishes = db.Dishes.AsNoTracking().Where(d => d.RestaurantId == restaurantId);

        // US-08 AC1: optional filters.
        if (query.Category is DishCategory category)
        {
            dishes = dishes.Where(d => d.Category == category);
        }

        if (query.MaxPrice is decimal maxPrice)
        {
            dishes = dishes.Where(d => d.Price <= maxPrice);
        }

        if (query.AvailableOnly)
        {
            dishes = dishes.Where(d => d.IsAvailable);
        }

        if (query.VegetarianOnly)
        {
            dishes = dishes.Where(d => d.IsVegetarian); // US-15 AC3
        }

        // US-08 AC2: sort by price or name, with Id as the tie-breaker for stable paging.
        bool descending = query.SortDirection == SortDirection.Desc;
        dishes = query.SortBy switch
        {
            MenuSortField.Price => descending
                ? dishes.OrderByDescending(d => d.Price).ThenByDescending(d => d.Id)
                : dishes.OrderBy(d => d.Price).ThenBy(d => d.Id),
            _ => descending
                ? dishes.OrderByDescending(d => d.Name).ThenByDescending(d => d.Id)
                : dishes.OrderBy(d => d.Name).ThenBy(d => d.Id)
        };

        return await dishes.Select(ToResponse).ToPagedResultAsync(query.Page, query.PageSize, cancellationToken);
    }

    // An expression (not a compiled method), so EF can translate it into the SELECT column list.
    private static readonly System.Linq.Expressions.Expression<Func<Dish, DishResponse>> ToResponse =
        d => new DishResponse(d.Id, d.RestaurantId, d.Name, d.Description, d.Price, d.Category, d.IsAvailable, d.IsVegetarian);
}
