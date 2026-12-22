using System.ComponentModel.DataAnnotations;
using QuickBite.Application.Common;
using QuickBite.Domain.Orders;

namespace QuickBite.Application.Orders;

/// <summary>US-10 request: which customer, which restaurant, which dishes and how many.</summary>
public sealed record PlaceOrderRequest : IValidatableObject
{
    [Range(1, int.MaxValue)]
    public int CustomerId { get; init; }

    [Range(1, int.MaxValue)]
    public int RestaurantId { get; init; }

    /// <summary>1 to 20 different dishes (US-10 AC2).</summary>
    [Required]
    [Length(Order.MinDistinctDishes, Order.MaxDistinctDishes,
        ErrorMessage = "An order must contain between 1 and 20 different dishes.")]
    public List<OrderItemRequest> Items { get; init; } = [];

    /// <summary>
    /// Rules that look at more than one field. These run after the attribute checks, and a failure is
    /// still an automatic 400 (the request alone shows it is wrong; no database needed).
    /// </summary>
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        // A JSON body such as "items": [null] gets past the attribute checks (they only look at the list
        // itself), so reject empty entries here before reading any item's fields.
        if (Items.Any(i => i is null))
        {
            yield return new ValidationResult("Every item must have a dishId and a quantity; empty items are not allowed.", [nameof(Items)]);
            yield break;
        }

        // AC3: the same dish cannot appear twice; increase its quantity instead.
        List<int> duplicates = Items
            .GroupBy(i => i.DishId)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .ToList();

        if (duplicates.Count > 0)
        {
            yield return new ValidationResult(
                $"The same dish cannot appear twice in one order; increase its quantity instead. Repeated dish ids: {string.Join(", ", duplicates)}.",
                [nameof(Items)]);
        }
    }
}

public sealed record OrderItemRequest
{
    [Range(1, int.MaxValue)]
    public int DishId { get; init; }

    /// <summary>1 to 10 (US-10 AC2).</summary>
    [Range(Order.MinQuantity, Order.MaxQuantity)]
    public int Quantity { get; init; }
}

/// <summary>US-13 request: the status the order should move to, e.g. { "status": "Preparing" }.</summary>
public sealed record ChangeOrderStatusRequest
{
    [Required, EnumDataType(typeof(OrderStatus))]
    public OrderStatus? Status { get; init; }
}

/// <summary>US-14 + US-16 request: { "reason": "Ordered by mistake" }. Required from Sprint 2, max 250 characters.</summary>
public sealed record CancelOrderRequest
{
    [Required, StringLength(Order.CancellationReasonMaxLength)]
    public string Reason { get; init; } = string.Empty;
}

/// <summary>US-10 response and US-11 details: everything the customer ordered and paid.</summary>
public sealed record OrderResponse(
    int Id,
    OrderStatus Status,
    int RestaurantId,
    string RestaurantName,
    int CustomerId,
    string CustomerName,
    DateTimeOffset PlacedAt,
    DateTimeOffset StatusChangedAt,
    IReadOnlyList<OrderItemResponse> Items,
    decimal Subtotal,
    decimal DeliveryFee,
    decimal Total,
    string? CancellationReason,   // US-16 AC3: only set for orders cancelled from Sprint 2 onwards
    DateTimeOffset? CancelledAt);

public sealed record OrderItemResponse(
    int DishId,
    string DishName,
    decimal UnitPrice,
    int Quantity,
    decimal LineTotal);

/// <summary>One row of a customer's order history (US-12 AC3): no dish list, just the headline numbers.</summary>
public sealed record OrderSummary(
    int Id,
    string RestaurantName,
    int DishCount,
    decimal Total,
    OrderStatus Status,
    DateTimeOffset PlacedAt);

/// <summary>US-12 query string: ?status=Delivered&amp;page=1&amp;pageSize=20</summary>
public sealed record OrderHistoryQuery : PageRequest
{
    [EnumDataType(typeof(OrderStatus))]
    public OrderStatus? Status { get; init; }
}

public interface IOrderQueries
{
    /// <summary>US-11. Throws NotFoundException when the order does not exist.</summary>
    Task<OrderResponse> GetAsync(int orderId, CancellationToken cancellationToken);

    /// <summary>US-12. Throws NotFoundException when the customer does not exist.</summary>
    Task<PagedResult<OrderSummary>> GetHistoryAsync(int customerId, OrderHistoryQuery query, CancellationToken cancellationToken);
}
