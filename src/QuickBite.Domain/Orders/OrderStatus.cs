namespace QuickBite.Domain.Orders;

/// <summary>
/// Where an order is in its life. Allowed moves (US-13, US-14):
/// Placed -> Preparing -> OutForDelivery -> Delivered, and Placed -> Cancelled.
/// Delivered and Cancelled are final.
/// </summary>
public enum OrderStatus
{
    Placed,
    Preparing,
    OutForDelivery,
    Delivered,
    Cancelled
}
