using System.ComponentModel.DataAnnotations;
using QuickBite.Application.Common;
using QuickBite.Domain.Restaurants;

namespace QuickBite.Application.Restaurants;

// Request/response shapes (DTOs) for restaurants. These are the API contract; entities never leave the server.
// Validation attributes here give an automatic 400 ValidationProblemDetails before any handler runs.

/// <summary>US-01 request.</summary>
public sealed record CreateRestaurantRequest
{
    [Required, StringLength(Restaurant.NameMaxLength)]
    public string Name { get; init; } = string.Empty;

    [Required, StringLength(Restaurant.CityMaxLength)]
    public string City { get; init; } = string.Empty;
}

/// <summary>US-04 request: { "isOpen": true }.</summary>
public sealed record SetRestaurantStatusRequest
{
    [Required] // nullable + Required: a missing value is a 400, not silently "false"
    public bool? IsOpen { get; init; }
}

/// <summary>US-01 response and US-03 details.</summary>
public sealed record RestaurantResponse(
    int Id,
    string Name,
    string City,
    bool IsOpen,
    DateTimeOffset JoinedAt,
    int AvailableDishCount);

/// <summary>One row in the US-02 browse list.</summary>
public sealed record RestaurantSummary(
    int Id,
    string Name,
    string City,
    bool IsOpen,
    DateTimeOffset JoinedAt);

public enum RestaurantSortField
{
    Name,
    JoinedAt
}

/// <summary>US-02 query string: ?city=Bengaluru&amp;isOpen=true&amp;sortBy=Name&amp;sortDirection=Desc&amp;page=1&amp;pageSize=20</summary>
public sealed record RestaurantListQuery : PageRequest
{
    [StringLength(Restaurant.CityMaxLength)]
    public string? City { get; init; }

    public bool? IsOpen { get; init; }

    /// <summary>Name or JoinedAt. Anything else is rejected with 400 (US-02 AC2).</summary>
    [EnumDataType(typeof(RestaurantSortField))]
    public RestaurantSortField SortBy { get; init; } = RestaurantSortField.Name;

    [EnumDataType(typeof(SortDirection))]
    public SortDirection SortDirection { get; init; } = SortDirection.Asc;
}

/// <summary>Read side for restaurants: projections straight from the database into DTOs.</summary>
public interface IRestaurantQueries
{
    /// <summary>Throws NotFoundException when the restaurant does not exist.</summary>
    Task<RestaurantResponse> GetAsync(int id, CancellationToken cancellationToken);

    Task<PagedResult<RestaurantSummary>> ListAsync(RestaurantListQuery query, CancellationToken cancellationToken);
}
