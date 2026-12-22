using QuickBite.Domain.Common;
using QuickBite.Domain.Orders;

namespace QuickBite.UnitTests.Domain;

public sealed class OrderLifecycleTests
{
    private static readonly DateTimeOffset Later = TestData.Now.AddMinutes(10);

    [Fact]
    public void MoveTo_EachNextStep_ReachesDeliveredAndRecordsTime()
    {
        Order order = TestData.PlacedOrder();

        order.MoveTo(OrderStatus.Preparing, Later);
        order.MoveTo(OrderStatus.OutForDelivery, Later.AddMinutes(1));
        order.MoveTo(OrderStatus.Delivered, Later.AddMinutes(2));

        Assert.Equal(OrderStatus.Delivered, order.Status);
        Assert.Equal(Later.AddMinutes(2), order.StatusChangedAt);
    }

    /// <summary>Every (from, to) pair that is NOT the single next step must be refused with a conflict.</summary>
    public static TheoryData<OrderStatus, OrderStatus> IllegalMoves()
    {
        TheoryData<OrderStatus, OrderStatus> data = new();
        foreach (OrderStatus from in Enum.GetValues<OrderStatus>())
        {
            foreach (OrderStatus to in Enum.GetValues<OrderStatus>())
            {
                if (Order.NextStatus(from) != to)
                {
                    data.Add(from, to);
                }
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(IllegalMoves))]
    public void MoveTo_NotTheNextStep_ThrowsConflictAndKeepsStatus(OrderStatus from, OrderStatus to)
    {
        Order order = OrderIn(from);

        Assert.Throws<ConflictException>(() => order.MoveTo(to, Later));
        Assert.Equal(from, order.Status);
    }

    [Fact]
    public void Cancel_WhilePlaced_CancelsAndRecordsTime()
    {
        Order order = TestData.PlacedOrder();

        order.Cancel("Changed my mind", Later);

        Assert.Equal(OrderStatus.Cancelled, order.Status);
        Assert.Equal(Later, order.StatusChangedAt);
    }

    [Theory]
    [InlineData(OrderStatus.Preparing)]
    [InlineData(OrderStatus.OutForDelivery)]
    [InlineData(OrderStatus.Delivered)]
    [InlineData(OrderStatus.Cancelled)]
    public void Cancel_NotPlaced_ThrowsConflictWithReason(OrderStatus status)
    {
        Order order = OrderIn(status);

        ConflictException ex = Assert.Throws<ConflictException>(() => order.Cancel("Changed my mind", Later));
        Assert.Contains(status.ToString(), ex.Message);
    }

    /// <summary>Walks a fresh order to the requested status using only legal moves.</summary>
    private static Order OrderIn(OrderStatus status)
    {
        Order order = TestData.PlacedOrder();
        if (status == OrderStatus.Cancelled)
        {
            order.Cancel("Changed my mind", TestData.Now);
            return order;
        }

        while (order.Status != status)
        {
            order.MoveTo(Order.NextStatus(order.Status)!.Value, TestData.Now);
        }

        return order;
    }
}
