using QuickBite.Domain.Common;
using QuickBite.Domain.Restaurants;

namespace QuickBite.Domain.Orders;

/// <summary>
/// An order placed by one customer with one restaurant. This is the "aggregate root": the order and its
/// lines are created, priced and changed only through the methods below, so every rule about money and
/// status lives in this one class and is covered by unit tests.
/// </summary>
public sealed class Order : Entity
{
    public const int MinDistinctDishes = 1;
    public const int MaxDistinctDishes = 20;
    public const int MinQuantity = 1;
    public const int MaxQuantity = 10;
    public const int CancellationReasonMaxLength = 250;

    private readonly List<OrderItem> _items = [];

    private Order()
    {
        // For EF Core only.
    }

    public int CustomerId { get; private set; }
    public int RestaurantId { get; private set; }
    public OrderStatus Status { get; private set; }
    public DateTimeOffset PlacedAt { get; private set; }
    public DateTimeOffset StatusChangedAt { get; private set; }

    /// <summary>Sum of all line totals (what the dishes cost).</summary>
    public decimal Subtotal { get; private set; }

    public decimal DeliveryFee { get; private set; }

    /// <summary>Subtotal + delivery fee: what the customer is charged.</summary>
    public decimal Total { get; private set; }

    /// <summary>US-16 (Sprint 2): why the customer cancelled. Null for orders cancelled before Sprint 2 (AC4).</summary>
    public string? CancellationReason { get; private set; }

    /// <summary>US-16 (Sprint 2): when it was cancelled. Null for orders cancelled before Sprint 2 (AC4).</summary>
    public DateTimeOffset? CancelledAt { get; private set; }

    public IReadOnlyList<OrderItem> Items => _items.AsReadOnly();

    /// <summary>
    /// US-10: place an order. Checks every rule, then snapshots names and prices and works out the money.
    /// </summary>
    /// <param name="customerId">The customer placing the order (existence already checked by the caller).</param>
    /// <param name="restaurant">The restaurant ordered from (existence already checked by the caller).</param>
    /// <param name="lines">Which dishes and how many.</param>
    /// <param name="dishesFound">The dishes loaded from the database for the requested ids (in one query).</param>
    /// <param name="feePolicy">The delivery-fee rule, built from configuration.</param>
    /// <param name="now">The current time (passed in so tests can control it).</param>
    public static Order Place(
        int customerId,
        Restaurant restaurant,
        IReadOnlyCollection<OrderLine> lines,
        IReadOnlyCollection<Dish> dishesFound,
        DeliveryFeePolicy feePolicy,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(restaurant);
        ArgumentNullException.ThrowIfNull(lines);
        ArgumentNullException.ThrowIfNull(dishesFound);
        ArgumentNullException.ThrowIfNull(feePolicy);

        // 1. Shape of the request (normally already rejected with 400 by request validation).
        if (lines.Count is < MinDistinctDishes or > MaxDistinctDishes)
        {
            throw new DomainValidationException($"An order must contain between {MinDistinctDishes} and {MaxDistinctDishes} different dishes.");
        }

        if (lines.Any(l => l.Quantity is < MinQuantity or > MaxQuantity))
        {
            throw new DomainValidationException($"Each quantity must be between {MinQuantity} and {MaxQuantity}.");
        }

        if (lines.Select(l => l.DishId).Distinct().Count() != lines.Count)
        {
            throw new DomainValidationException("The same dish cannot appear twice in one order; increase its quantity instead.");
        }

        // 2. Business rules that needed the database (US-10 AC5, AC6) -> 422.
        if (!restaurant.IsOpen)
        {
            throw new BusinessRuleException($"Restaurant '{restaurant.Name}' is closed and is not accepting orders.");
        }

        Dictionary<int, Dish> dishesById = dishesFound.ToDictionary(d => d.Id);
        List<DishProblem> problems = [];
        foreach (OrderLine line in lines)
        {
            if (!dishesById.TryGetValue(line.DishId, out Dish? dish) || dish.RestaurantId != restaurant.Id)
            {
                // A dish that does not exist is, from the customer's view, "not on this restaurant's menu".
                problems.Add(new DishProblem(line.DishId, dish?.Name, "Dish is not on this restaurant's menu."));
            }
            else if (!dish.IsAvailable)
            {
                problems.Add(new DishProblem(dish.Id, dish.Name, "Dish is currently unavailable."));
            }
        }

        if (problems.Count > 0)
        {
            throw new BusinessRuleException("Some dishes cannot be ordered.", problems);
        }

        // 3. Build the order: snapshot each dish as it is right now, then do the money.
        Order order = new()
        {
            CustomerId = customerId,
            RestaurantId = restaurant.Id,
            Status = OrderStatus.Placed,   // US-10 AC10
            PlacedAt = now,
            StatusChangedAt = now
        };

        foreach (OrderLine line in lines)
        {
            Dish dish = dishesById[line.DishId];
            order._items.Add(new OrderItem(dish.Id, dish.Name, dish.Price, line.Quantity));
        }

        order.Subtotal = Money.Round(order._items.Sum(i => i.LineTotal));
        order.DeliveryFee = feePolicy.CalculateFor(order.Subtotal);
        order.Total = Money.Round(order.Subtotal + order.DeliveryFee);
        return order;
    }

    /// <summary>
    /// US-13: move the order one step forward. The caller says which status it wants; only the next
    /// step in the chain is accepted. Skipping, going backwards or changing a final order -> 409.
    /// </summary>
    public void MoveTo(OrderStatus target, DateTimeOffset now)
    {
        if (IsFinal(Status))
        {
            throw new ConflictException($"Order is already {Status} and its status can no longer change.");
        }

        if (target == OrderStatus.Cancelled)
        {
            throw new ConflictException("Use the cancel action to cancel an order.");
        }

        OrderStatus? next = NextStatus(Status);
        if (target != next)
        {
            throw new ConflictException($"Cannot move order from {Status} to {target}. The next allowed status is {next}.");
        }

        Status = target;
        StatusChangedAt = now; // US-13 AC4
    }

    /// <summary>
    /// US-14: cancel. Only allowed while the restaurant has not started preparing it.
    /// US-16 (Sprint 2): a reason (max 250 characters) is now required and stored with the cancellation time.
    /// </summary>
    public void Cancel(string reason, DateTimeOffset now)
    {
        string validReason = Guard.RequiredText(reason, "Cancellation reason", CancellationReasonMaxLength);

        if (Status != OrderStatus.Placed)
        {
            throw new ConflictException($"Order cannot be cancelled because it is already {Status}. Orders can only be cancelled while Placed.");
        }

        Status = OrderStatus.Cancelled;
        StatusChangedAt = now;
        CancellationReason = validReason;
        CancelledAt = now;
    }

    /// <summary>The single step forward from a status, or null when there is none.</summary>
    public static OrderStatus? NextStatus(OrderStatus current) => current switch
    {
        OrderStatus.Placed => OrderStatus.Preparing,
        OrderStatus.Preparing => OrderStatus.OutForDelivery,
        OrderStatus.OutForDelivery => OrderStatus.Delivered,
        _ => null
    };

    public static bool IsFinal(OrderStatus status) => status is OrderStatus.Delivered or OrderStatus.Cancelled;
}
