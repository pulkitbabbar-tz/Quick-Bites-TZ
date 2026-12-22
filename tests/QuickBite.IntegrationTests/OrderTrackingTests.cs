using System.Net;
using System.Text.Json;
using QuickBite.Application.Common;
using QuickBite.Application.Orders;
using QuickBite.Domain.Orders;
using QuickBite.IntegrationTests.Infrastructure;

namespace QuickBite.IntegrationTests;

public sealed class OrderTrackingTests(QuickBiteApiFactory factory) : IntegrationTestBase(factory)
{
    [Fact]
    public async Task Get_ExistingOrder_ShowsEverythingTheCustomerPaidFor() // US-11 AC1
    {
        int restaurantId = await Api.CreateRestaurantAsync(name: "Dilli Darbar");
        int dishId = await Api.AddDishAsync(restaurantId, 260m, "Paneer Tikka");
        int customerId = await Api.RegisterCustomerAsync();
        int orderId = await Api.PlaceOrderAndGetIdAsync(customerId, restaurantId, (dishId, 2));

        OrderResponse order = await Api.GetAsync<OrderResponse>($"/api/orders/{orderId}");

        Assert.Equal("Dilli Darbar", order.RestaurantName);
        Assert.Equal("Test Customer", order.CustomerName);
        Assert.Equal(OrderStatus.Placed, order.Status);
        OrderItemResponse line = Assert.Single(order.Items);
        Assert.Equal(("Paneer Tikka", 2, 260m, 520m), (line.DishName, line.Quantity, line.UnitPrice, line.LineTotal));
        Assert.Equal((520m, 0m, 520m), (order.Subtotal, order.DeliveryFee, order.Total));
    }

    [Fact]
    public async Task Get_UnknownOrder_Returns404() // US-11 AC2
    {
        HttpResponseMessage response = await Api.Http.GetAsync("/api/orders/987654");

        await response.ProblemAsync(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task History_NewestFirstPagedWithSummaryRows() // US-12 AC1, AC3
    {
        int restaurantId = await Api.CreateRestaurantAsync();
        int dosa = await Api.AddDishAsync(restaurantId, 120m);
        int coffee = await Api.AddDishAsync(restaurantId, 40m);
        int customerId = await Api.RegisterCustomerAsync();
        int first = await Api.PlaceOrderAndGetIdAsync(customerId, restaurantId, (dosa, 1));
        int second = await Api.PlaceOrderAndGetIdAsync(customerId, restaurantId, (dosa, 1), (coffee, 2));
        int third = await Api.PlaceOrderAndGetIdAsync(customerId, restaurantId, (coffee, 1));

        PagedResult<OrderSummary> page1 = await Api.GetAsync<PagedResult<OrderSummary>>($"/api/customers/{customerId}/orders?pageSize=2");
        PagedResult<OrderSummary> page2 = await Api.GetAsync<PagedResult<OrderSummary>>($"/api/customers/{customerId}/orders?pageSize=2&page=2");

        Assert.Equal([third, second], page1.Items.Select(o => o.Id));
        Assert.Equal([first], page2.Items.Select(o => o.Id));
        Assert.Equal((3, 2), (page1.TotalCount, page1.TotalPages));
        OrderSummary secondSummary = page1.Items[1];
        Assert.Equal(2, secondSummary.DishCount);
        Assert.Equal(240m, secondSummary.Total); // 120 + 80 = 200, + 40 delivery
    }

    [Fact]
    public async Task History_FilterByStatus_ReturnsOnlyThatStatus() // US-12 AC2
    {
        int restaurantId = await Api.CreateRestaurantAsync();
        int dishId = await Api.AddDishAsync(restaurantId, 100m);
        int customerId = await Api.RegisterCustomerAsync();
        int cancelled = await Api.PlaceOrderAndGetIdAsync(customerId, restaurantId, (dishId, 1));
        await Api.PlaceOrderAndGetIdAsync(customerId, restaurantId, (dishId, 1));
        await Api.PostAsync($"/api/orders/{cancelled}/cancel", new { reason = "Changed my mind" });

        PagedResult<OrderSummary> history = await Api.GetAsync<PagedResult<OrderSummary>>(
            $"/api/customers/{customerId}/orders?status=Cancelled");

        Assert.Equal(cancelled, Assert.Single(history.Items).Id);
    }

    [Fact]
    public async Task History_CustomerWithNoOrders_ReturnsEmptyPage() // US-12 AC4
    {
        int customerId = await Api.RegisterCustomerAsync();

        PagedResult<OrderSummary> history = await Api.GetAsync<PagedResult<OrderSummary>>($"/api/customers/{customerId}/orders");

        Assert.Empty(history.Items);
        Assert.Equal(0, history.TotalCount);
    }

    [Fact]
    public async Task History_UnknownCustomer_Returns404() // US-12 AC4
    {
        HttpResponseMessage response = await Api.Http.GetAsync("/api/customers/987654/orders");

        await response.ProblemAsync(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ChangeStatus_OneStepAtATime_ReachesDelivered() // US-13 AC1, AC4
    {
        int orderId = await NewOrderAsync();
        OrderResponse before = await Api.GetAsync<OrderResponse>($"/api/orders/{orderId}");

        foreach (string status in new[] { "Preparing", "OutForDelivery", "Delivered" })
        {
            await (await Api.PatchAsync($"/api/orders/{orderId}/status", new { status })).ShouldBe(HttpStatusCode.NoContent);
        }

        OrderResponse after = await Api.GetAsync<OrderResponse>($"/api/orders/{orderId}");
        Assert.Equal(OrderStatus.Delivered, after.Status);
        Assert.True(after.StatusChangedAt > before.StatusChangedAt);
    }

    [Theory]
    [InlineData("OutForDelivery")] // skip a step
    [InlineData("Delivered")]      // skip two
    [InlineData("Placed")]         // stay / go nowhere
    [InlineData("Cancelled")]      // cancelling has its own action
    public async Task ChangeStatus_NotTheNextStep_Returns409(string status) // US-13 AC2
    {
        int orderId = await NewOrderAsync();

        HttpResponseMessage response = await Api.PatchAsync($"/api/orders/{orderId}/status", new { status });

        await response.ProblemAsync(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task ChangeStatus_Backwards_Returns409() // US-13 AC2
    {
        int orderId = await NewOrderAsync();
        await Api.PatchAsync($"/api/orders/{orderId}/status", new { status = "Preparing" });
        await Api.PatchAsync($"/api/orders/{orderId}/status", new { status = "OutForDelivery" });

        HttpResponseMessage response = await Api.PatchAsync($"/api/orders/{orderId}/status", new { status = "Preparing" });

        await response.ProblemAsync(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task ChangeStatus_AfterCancelled_Returns409() // US-13 AC3
    {
        int orderId = await NewOrderAsync();
        await Api.PostAsync($"/api/orders/{orderId}/cancel", new { reason = "Changed my mind" });

        HttpResponseMessage response = await Api.PatchAsync($"/api/orders/{orderId}/status", new { status = "Preparing" });

        await response.ProblemAsync(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task ChangeStatus_InvalidStatusValue_Returns400()
    {
        int orderId = await NewOrderAsync();

        HttpResponseMessage response = await Api.PatchAsync($"/api/orders/{orderId}/status", new { status = "Teleported" });

        await response.ProblemAsync(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ChangeStatus_TwoManagersAtOnce_OnlyOneWins() // concurrency safety
    {
        int orderId = await NewOrderAsync();

        HttpResponseMessage[] responses = await Task.WhenAll(
            Api.PatchAsync($"/api/orders/{orderId}/status", new { status = "Preparing" }),
            Api.PatchAsync($"/api/orders/{orderId}/status", new { status = "Preparing" }));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.NoContent);
        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Cancel_WhilePlaced_CancelsTheOrder() // US-14 AC1
    {
        int orderId = await NewOrderAsync();

        await (await Api.PostAsync($"/api/orders/{orderId}/cancel", new { reason = "Changed my mind" })).ShouldBe(HttpStatusCode.NoContent);

        Assert.Equal(OrderStatus.Cancelled, (await Api.GetAsync<OrderResponse>($"/api/orders/{orderId}")).Status);
    }

    [Fact]
    public async Task Cancel_AfterPreparationStarted_Returns409SayingWhy() // US-14 AC2
    {
        int orderId = await NewOrderAsync();
        await Api.PatchAsync($"/api/orders/{orderId}/status", new { status = "Preparing" });

        HttpResponseMessage response = await Api.PostAsync($"/api/orders/{orderId}/cancel", new { reason = "Changed my mind" });

        JsonElement problem = await response.ProblemAsync(HttpStatusCode.Conflict);
        Assert.Contains("Preparing", problem.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Cancel_UnknownOrder_Returns404() // US-14 AC3
    {
        HttpResponseMessage response = await Api.PostAsync("/api/orders/987654/cancel", new { reason = "Changed my mind" });

        await response.ProblemAsync(HttpStatusCode.NotFound);
    }

    private async Task<int> NewOrderAsync()
    {
        int restaurantId = await Api.CreateRestaurantAsync();
        int dishId = await Api.AddDishAsync(restaurantId, 100m);
        int customerId = await Api.RegisterCustomerAsync();
        return await Api.PlaceOrderAndGetIdAsync(customerId, restaurantId, (dishId, 1));
    }
}
