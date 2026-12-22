using System.ComponentModel.DataAnnotations;
using QuickBite.Domain.Orders;

namespace QuickBite.Application.Common;

/// <summary>
/// The "DeliveryFee" section of appsettings.json (US-10 AC8: change the fee or threshold without a code change).
/// Validated when the app starts: a broken value stops start-up instead of failing on the first order.
/// </summary>
public sealed class DeliveryFeeOptions
{
    public const string SectionName = "DeliveryFee";

    /// <summary>Charged when the dishes cost less than the threshold. Default 40.</summary>
    [Range(0, 10_000)]
    public decimal Fee { get; init; } = 40m;

    /// <summary>From this subtotal upwards, delivery is free. Default 500.</summary>
    [Range(0, 1_000_000)]
    public decimal FreeDeliveryThreshold { get; init; } = 500m;

    public DeliveryFeePolicy ToPolicy() => new(Fee, FreeDeliveryThreshold);
}
