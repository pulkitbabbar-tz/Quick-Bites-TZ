using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using QuickBite.Application.Common;
using QuickBite.Domain.Common;
using QuickBite.Domain.Orders;
using QuickBite.Domain.Restaurants;

namespace QuickBite.Application.Orders;

/// <summary>
/// US-10: place an order. The handler only fetches what the rules need; the rules themselves
/// (closed restaurant, problem dishes, snapshot, pricing) live in <see cref="Order.Place"/>.
/// </summary>
public sealed class PlaceOrderHandler(
    ICustomerRepository customers,
    IRestaurantRepository restaurants,
    IDishRepository dishes,
    IOrderRepository orders,
    IUnitOfWork unitOfWork,
    IOrderQueries orderQueries,
    IOptions<DeliveryFeeOptions> deliveryFeeOptions,
    TimeProvider clock,
    ILogger<PlaceOrderHandler> logger)
{
    public async Task<OrderResponse> HandleAsync(PlaceOrderRequest request, CancellationToken cancellationToken)
    {
        // AC4: customer and restaurant must exist -> otherwise 404.
        if (!await customers.ExistsAsync(request.CustomerId, cancellationToken))
        {
            throw new NotFoundException("Customer", request.CustomerId);
        }

        Restaurant restaurant = await restaurants.GetByIdAsync(request.RestaurantId, cancellationToken)
            ?? throw new NotFoundException("Restaurant", request.RestaurantId);

        // All requested dishes in ONE query (WHERE Id = ANY(...)), never one query per dish.
        List<OrderLine> lines = request.Items.Select(i => new OrderLine(i.DishId, i.Quantity)).ToList();
        IReadOnlyList<Dish> dishesFound = await dishes.GetByIdsAsync(lines.Select(l => l.DishId).ToList(), cancellationToken);

        // AC5-AC10: the domain decides (422 for closed restaurant / problem dishes) and prices the order.
        Order order = Order.Place(
            request.CustomerId,
            restaurant,
            lines,
            dishesFound,
            deliveryFeeOptions.Value.ToPolicy(),
            clock.GetUtcNow());

        orders.Add(order);
        await unitOfWork.SaveChangesAsync(cancellationToken); // order + all its lines in one transaction

        logger.OrderPlaced(order.Id, order.CustomerId, order.RestaurantId, order.Items.Count,
            order.Subtotal, order.DeliveryFee, order.Total);

        return await orderQueries.GetAsync(order.Id, cancellationToken); // same shape as GET /api/orders/{id}
    }
}

/// <summary>US-13: the restaurant moves an order one step forward.</summary>
public sealed class ChangeOrderStatusHandler(
    IOrderRepository orders,
    IUnitOfWork unitOfWork,
    TimeProvider clock,
    ILogger<ChangeOrderStatusHandler> logger)
{
    public async Task HandleAsync(int orderId, ChangeOrderStatusRequest request, CancellationToken cancellationToken)
    {
        Order order = await orders.GetByIdAsync(orderId, cancellationToken)
            ?? throw new NotFoundException("Order", orderId);

        OrderStatus from = order.Status;
        order.MoveTo(request.Status!.Value, clock.GetUtcNow()); // 409 if it skips, goes back or is final
        await unitOfWork.SaveChangesAsync(cancellationToken);   // 409 if someone else changed it meanwhile

        logger.OrderStatusChanged(order.Id, from, order.Status);
    }
}

/// <summary>US-14: the customer cancels an order that has not started cooking. US-16: with a reason.</summary>
public sealed class CancelOrderHandler(
    IOrderRepository orders,
    IUnitOfWork unitOfWork,
    TimeProvider clock,
    ILogger<CancelOrderHandler> logger)
{
    public async Task HandleAsync(int orderId, CancelOrderRequest request, CancellationToken cancellationToken)
    {
        Order order = await orders.GetByIdAsync(orderId, cancellationToken)
            ?? throw new NotFoundException("Order", orderId); // AC3

        OrderStatus from = order.Status;
        order.Cancel(request.Reason, clock.GetUtcNow()); // US-14 AC2: 409 unless still Placed; US-16: reason + time stored
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.OrderStatusChanged(order.Id, from, order.Status);
    }
}
