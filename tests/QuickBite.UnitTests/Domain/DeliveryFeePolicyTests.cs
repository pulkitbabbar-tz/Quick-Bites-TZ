using QuickBite.Domain.Common;
using QuickBite.Domain.Orders;

namespace QuickBite.UnitTests.Domain;

public sealed class DeliveryFeePolicyTests
{
    // The exact examples from the brief's "Delivery fee examples" table.
    [Theory]
    [InlineData("320.00", "40.00")]
    [InlineData("499.99", "40.00")]
    [InlineData("500.00", "0.00")]
    [InlineData("1250.00", "0.00")]
    public void CalculateFor_DefaultPolicy_MatchesBriefExamples(string subtotal, string expectedFee)
    {
        DeliveryFeePolicy policy = new(40m, 500m);

        decimal fee = policy.CalculateFor(decimal.Parse(subtotal, System.Globalization.CultureInfo.InvariantCulture));

        Assert.Equal(decimal.Parse(expectedFee, System.Globalization.CultureInfo.InvariantCulture), fee);
    }

    [Fact]
    public void CalculateFor_ConfiguredValues_UsesThemInsteadOfDefaults()
    {
        DeliveryFeePolicy policy = new(fee: 25m, freeDeliveryThreshold: 300m);

        Assert.Equal(25m, policy.CalculateFor(299.99m));
        Assert.Equal(0m, policy.CalculateFor(300m));
    }

    [Fact]
    public void Constructor_NegativeFee_Throws()
    {
        Assert.Throws<DomainValidationException>(() => new DeliveryFeePolicy(-1m, 500m));
    }
}
