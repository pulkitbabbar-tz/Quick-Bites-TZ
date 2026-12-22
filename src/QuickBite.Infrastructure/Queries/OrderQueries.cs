using Microsoft.EntityFrameworkCore;
using QuickBite.Application.Common;
using QuickBite.Application.Orders;
using QuickBite.Domain.Common;
using QuickBite.Infrastructure.Persistence;

namespace QuickBite.Infrastructure.Queries;

internal sealed class OrderQueries(QuickBiteDbContext db) : IOrderQueries
{
    /// <summary>
    /// US-11: the full order in ONE SQL statement (AC3: no query per dish). The projection joins the
    /// restaurant and customer names and pulls the lines in the same round trip. Dish names and prices
    /// come from the order's own snapshot columns, never from today's menu.
    /// </summary>
    public async Task<OrderResponse> GetAsync(int orderId, CancellationToken cancellationToken)
    {
        OrderResponse? order = await db.Orders
            .AsNoTracking()
            .Where(o => o.Id == orderId)
            .Select(o => new OrderResponse(
                o.Id,
                o.Status,
                o.RestaurantId,
                db.Restaurants.Where(r => r.Id == o.RestaurantId).Select(r => r.Name).First(),
                o.CustomerId,
                db.Customers.Where(c => c.Id == o.CustomerId).Select(c => c.FullName).First(),
                o.PlacedAt,
                o.StatusChangedAt,
                o.Items
                    .OrderBy(i => i.Id)
                    .Select(i => new OrderItemResponse(i.DishId, i.DishName, i.UnitPrice, i.Quantity, i.LineTotal))
                    .ToList(),
                o.Subtotal,
                o.DeliveryFee,
                o.Total,
                o.CancellationReason,
                o.CancelledAt))
            .FirstOrDefaultAsync(cancellationToken);

        return order ?? throw new NotFoundException("Order", orderId);
    }

    /// <summary>US-12: a customer's orders, newest first, optionally by status, one page at a time.</summary>
    public async Task<PagedResult<OrderSummary>> GetHistoryAsync(int customerId, OrderHistoryQuery query, CancellationToken cancellationToken)
    {
        // AC4: unknown customer -> 404; known customer with no orders -> empty page.
        if (!await db.Customers.AnyAsync(c => c.Id == customerId, cancellationToken))
        {
            throw new NotFoundException("Customer", customerId);
        }

        var orders = db.Orders.AsNoTracking().Where(o => o.CustomerId == customerId);

        if (query.Status is { } status)
        {
            orders = orders.Where(o => o.Status == status);
        }

        return await orders
            .OrderByDescending(o => o.PlacedAt)
            .ThenByDescending(o => o.Id)
            .Select(o => new OrderSummary(
                o.Id,
                db.Restaurants.Where(r => r.Id == o.RestaurantId).Select(r => r.Name).First(),
                o.Items.Count,          // AC3: number of dishes, not the dish list
                o.Total,
                o.Status,
                o.PlacedAt))
            .ToPagedResultAsync(query.Page, query.PageSize, cancellationToken);
    }
}
