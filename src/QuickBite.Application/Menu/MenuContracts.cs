using System.ComponentModel.DataAnnotations;
using QuickBite.Application.Common;
using QuickBite.Domain.Restaurants;

namespace QuickBite.Application.Menu;

/// <summary>US-05 (add) and US-06 (edit) request: the same rules apply to both (US-06 AC1).</summary>
public sealed record DishDetailsRequest
{
    [Required, StringLength(Dish.NameMaxLength)]
    public string Name { get; init; } = string.Empty;

    [StringLength(Dish.DescriptionMaxLength)]
    public string? Description { get; init; }

    /// <summary>Greater than 0 and at most 10,000, at most 2 decimal places (US-05 AC2).</summary>
    [Required]
    [Range(Dish.MinPriceExclusive, Dish.MaxPrice, MinimumIsExclusive = true)]
    [MaxDecimalPlaces(2)]
    public decimal? Price { get; init; }

    /// <summary>Starter, MainCourse, Dessert or Beverage.</summary>
    [Required, EnumDataType(typeof(DishCategory))]
    public DishCategory? Category { get; init; }

    /// <summary>US-15: mark the dish as vegetarian. Optional; leaving it out means "not vegetarian".</summary>
    public bool IsVegetarian { get; init; }
}

/// <summary>US-07 request: { "isAvailable": false }.</summary>
public sealed record SetDishAvailabilityRequest
{
    [Required]
    public bool? IsAvailable { get; init; }
}

public sealed record DishResponse(
    int Id,
    int RestaurantId,
    string Name,
    string? Description,
    decimal Price,
    DishCategory Category,
    bool IsAvailable,
    bool IsVegetarian);

public enum MenuSortField
{
    Name,
    Price
}

/// <summary>US-08 query string: ?category=Dessert&amp;maxPrice=200&amp;availableOnly=true&amp;vegetarianOnly=true&amp;sortBy=Price&amp;sortDirection=Asc</summary>
public sealed record MenuQuery : PageRequest
{
    [EnumDataType(typeof(DishCategory))]
    public DishCategory? Category { get; init; }

    [Range(0, Dish.MaxPrice)]
    public decimal? MaxPrice { get; init; }

    public bool AvailableOnly { get; init; }

    /// <summary>US-15 AC3: only vegetarian dishes.</summary>
    public bool VegetarianOnly { get; init; }

    /// <summary>Price or Name. Anything else is rejected with 400 (US-08 AC2).</summary>
    [EnumDataType(typeof(MenuSortField))]
    public MenuSortField SortBy { get; init; } = MenuSortField.Name;

    [EnumDataType(typeof(SortDirection))]
    public SortDirection SortDirection { get; init; } = SortDirection.Asc;
}

/// <summary>Read side for menus.</summary>
public interface IMenuQueries
{
    /// <summary>Throws NotFoundException when the restaurant or the dish (in that restaurant) does not exist.</summary>
    Task<DishResponse> GetDishAsync(int restaurantId, int dishId, CancellationToken cancellationToken);

    /// <summary>Throws NotFoundException when the restaurant does not exist (US-08 AC4).</summary>
    Task<PagedResult<DishResponse>> ListAsync(int restaurantId, MenuQuery query, CancellationToken cancellationToken);
}
