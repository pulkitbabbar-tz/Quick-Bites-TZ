using Microsoft.Extensions.Logging;
using QuickBite.Domain.Orders;

namespace QuickBite.Application.Orders;

/// <summary>
/// Structured log messages for the order flow (brief NFR). [LoggerMessage] generates the logging code at
/// compile time from a message TEMPLATE: {OrderId} etc. become separate searchable fields in the log, not
/// just text. No personal data (names, emails, phone numbers) is ever logged; only ids and amounts.
/// </summary>
internal static partial class OrderLog
{
    [LoggerMessage(EventId = 1001, Level = LogLevel.Information,
        Message = "Order {OrderId} placed by customer {CustomerId} at restaurant {RestaurantId}: {DishCount} dishes, subtotal {Subtotal}, delivery fee {DeliveryFee}, total {Total} INR")]
    public static partial void OrderPlaced(this ILogger logger, int orderId, int customerId, int restaurantId,
        int dishCount, decimal subtotal, decimal deliveryFee, decimal total);

    [LoggerMessage(EventId = 1002, Level = LogLevel.Information,
        Message = "Order {OrderId} status changed from {FromStatus} to {ToStatus}")]
    public static partial void OrderStatusChanged(this ILogger logger, int orderId, OrderStatus fromStatus, OrderStatus toStatus);
}
