using QuickBite.Domain.Common;

namespace QuickBite.Domain.Orders;

/// <summary>
/// The delivery-fee rule (US-10 AC8): charge <see cref="Fee"/> when the dishes cost less than
/// <see cref="FreeDeliveryThreshold"/>, otherwise delivery is free.
/// The numbers come from configuration (appsettings "DeliveryFee" section) so they can change without
/// a code change; the domain only knows the rule, not where the numbers live.
/// </summary>
public sealed record DeliveryFeePolicy
{
    public DeliveryFeePolicy(decimal fee, decimal freeDeliveryThreshold)
    {
        if (fee < 0 || freeDeliveryThreshold < 0)
        {
            throw new DomainValidationException("Delivery fee and free-delivery threshold cannot be negative.");
        }

        Fee = Money.Round(fee);
        FreeDeliveryThreshold = Money.Round(freeDeliveryThreshold);
    }

    public decimal Fee { get; }
    public decimal FreeDeliveryThreshold { get; }

    /// <summary>Examples with defaults 40 / 500: 320 -> 40, 499.99 -> 40, 500 -> 0.</summary>
    public decimal CalculateFor(decimal subtotal) => subtotal < FreeDeliveryThreshold ? Fee : 0m;
}
