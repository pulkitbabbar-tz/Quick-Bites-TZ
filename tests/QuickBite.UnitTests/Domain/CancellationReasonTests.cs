using QuickBite.Domain.Common;
using QuickBite.Domain.Orders;

namespace QuickBite.UnitTests.Domain;

/// <summary>US-16 (Sprint 2): reason for cancellation.</summary>
public sealed class CancellationReasonTests
{
    [Fact]
    public void Cancel_WithReason_StoresReasonAndTime()
    {
        Order order = TestData.PlacedOrder();
        DateTimeOffset when = TestData.Now.AddMinutes(5);

        order.Cancel("  Ordered by mistake ", when);

        Assert.Equal("Ordered by mistake", order.CancellationReason);
        Assert.Equal(when, order.CancelledAt);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Cancel_WithoutReason_ThrowsValidationAndStaysPlaced(string reason)
    {
        Order order = TestData.PlacedOrder();

        Assert.Throws<DomainValidationException>(() => order.Cancel(reason, TestData.Now));
        Assert.Equal(OrderStatus.Placed, order.Status);
    }

    [Fact]
    public void Cancel_ReasonOver250Characters_Throws()
    {
        Order order = TestData.PlacedOrder();

        Assert.Throws<DomainValidationException>(() => order.Cancel(new string('r', 251), TestData.Now));
    }

    [Fact]
    public void Cancel_ReasonOfExactly250Characters_IsAccepted()
    {
        Order order = TestData.PlacedOrder();

        order.Cancel(new string('r', 250), TestData.Now);

        Assert.Equal(250, order.CancellationReason!.Length);
    }

    [Fact]
    public void NewOrder_HasNoCancellationDetails()
    {
        Order order = TestData.PlacedOrder();

        Assert.Null(order.CancellationReason);
        Assert.Null(order.CancelledAt);
    }
}
