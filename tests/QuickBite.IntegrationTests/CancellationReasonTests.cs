using System.Net;
using QuickBite.Application.Orders;
using QuickBite.Domain.Orders;
using QuickBite.IntegrationTests.Infrastructure;

namespace QuickBite.IntegrationTests;

/// <summary>US-16 (Sprint 2): reason for cancellation.</summary>
public sealed class CancellationReasonTests(QuickBiteApiFactory factory) : IntegrationTestBase(factory)
{
    [Fact]
    public async Task Cancel_WithReason_DetailsShowReasonAndTime() // AC2, AC3
    {
        int orderId = await NewOrderAsync();

        await (await Api.PostAsync($"/api/orders/{orderId}/cancel", new { reason = "Ordered from the wrong restaurant" }))
            .ShouldBe(HttpStatusCode.NoContent);

        OrderResponse order = await Api.GetAsync<OrderResponse>($"/api/orders/{orderId}");
        Assert.Equal(OrderStatus.Cancelled, order.Status);
        Assert.Equal("Ordered from the wrong restaurant", order.CancellationReason);
        Assert.NotNull(order.CancelledAt);
        Assert.True(order.CancelledAt >= order.PlacedAt);
    }

    [Fact]
    public async Task Cancel_WithoutReason_Returns400AndOrderStaysPlaced() // AC1
    {
        int orderId = await NewOrderAsync();

        HttpResponseMessage response = await Api.PostAsync($"/api/orders/{orderId}/cancel", new { });

        var problem = await response.ProblemAsync(HttpStatusCode.BadRequest);
        Assert.True(problem.GetProperty("errors").TryGetProperty("Reason", out _));
        Assert.Equal(OrderStatus.Placed, (await Api.GetAsync<OrderResponse>($"/api/orders/{orderId}")).Status);
    }

    [Fact]
    public async Task Cancel_WithNoBodyAtAll_Returns400() // AC1
    {
        int orderId = await NewOrderAsync();

        HttpResponseMessage response = await Api.Http.PostAsync($"/api/orders/{orderId}/cancel", null);

        Assert.True(response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.UnsupportedMediaType,
            $"Expected 400/415, got {(int)response.StatusCode}");
    }

    [Fact]
    public async Task Cancel_ReasonOver250Characters_Returns400() // AC1
    {
        int orderId = await NewOrderAsync();

        HttpResponseMessage response = await Api.PostAsync($"/api/orders/{orderId}/cancel", new { reason = new string('r', 251) });

        await response.ProblemAsync(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Details_OfOrderThatWasNotCancelled_HaveNoCancellationFields()
    {
        int orderId = await NewOrderAsync();

        OrderResponse order = await Api.GetAsync<OrderResponse>($"/api/orders/{orderId}");

        Assert.Null(order.CancellationReason);
        Assert.Null(order.CancelledAt);
    }

    private async Task<int> NewOrderAsync()
    {
        int restaurantId = await Api.CreateRestaurantAsync();
        int dishId = await Api.AddDishAsync(restaurantId, 100m);
        int customerId = await Api.RegisterCustomerAsync();
        return await Api.PlaceOrderAndGetIdAsync(customerId, restaurantId, (dishId, 1));
    }
}
