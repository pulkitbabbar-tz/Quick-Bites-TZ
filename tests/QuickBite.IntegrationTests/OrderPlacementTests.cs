using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using QuickBite.Application.Orders;
using QuickBite.Domain.Orders;
using QuickBite.IntegrationTests.Infrastructure;

namespace QuickBite.IntegrationTests;

public sealed class OrderPlacementTests(QuickBiteApiFactory factory) : IntegrationTestBase(factory)
{
    [Theory] // the brief's delivery-fee table, end to end (US-10 AC8, AC9)
    [InlineData("320.00", "40.00", "360.00")]
    [InlineData("499.99", "40.00", "539.99")]
    [InlineData("500.00", "0.00", "500.00")]
    public async Task Place_Subtotal_ChargesBriefDeliveryFee(string subtotal, string fee, string total)
    {
        decimal Parse(string s) => decimal.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
        int restaurantId = await Api.CreateRestaurantAsync();
        int dishId = await Api.AddDishAsync(restaurantId, Parse(subtotal));
        int customerId = await Api.RegisterCustomerAsync();

        HttpResponseMessage response = await Api.PlaceOrderAsync(customerId, restaurantId, (dishId, 1));

        await response.ShouldBe(HttpStatusCode.Created);
        OrderResponse order = (await response.Content.ReadFromJsonAsync<OrderResponse>(ApiClient.Json))!;
        Assert.Equal(Parse(subtotal), order.Subtotal);
        Assert.Equal(Parse(fee), order.DeliveryFee);
        Assert.Equal(Parse(total), order.Total);
    }

    [Fact]
    public async Task Place_Valid_StoresSnapshotLinesStatusAndTime() // US-10 AC1, AC7, AC10
    {
        int restaurantId = await Api.CreateRestaurantAsync();
        int dosa = await Api.AddDishAsync(restaurantId, 120m, "Masala Dosa");
        int coffee = await Api.AddDishAsync(restaurantId, 40m, "Filter Coffee");
        int customerId = await Api.RegisterCustomerAsync();

        HttpResponseMessage response = await Api.PlaceOrderAsync(customerId, restaurantId, (dosa, 2), (coffee, 3));

        await response.ShouldBe(HttpStatusCode.Created);
        OrderResponse order = (await response.Content.ReadFromJsonAsync<OrderResponse>(ApiClient.Json))!;
        Assert.Equal(OrderStatus.Placed, order.Status);
        Assert.Equal($"/api/orders/{order.Id}", response.Headers.Location!.AbsolutePath);
        Assert.True(order.PlacedAt > DateTimeOffset.UtcNow.AddMinutes(-5));
        Assert.Collection(order.Items,
            i => { Assert.Equal("Masala Dosa", i.DishName); Assert.Equal(2, i.Quantity); Assert.Equal(240m, i.LineTotal); },
            i => { Assert.Equal("Filter Coffee", i.DishName); Assert.Equal(3, i.Quantity); Assert.Equal(120m, i.LineTotal); });
        Assert.Equal(360m, order.Subtotal);
        Assert.Equal(400m, order.Total);
    }

    [Fact]
    public async Task Place_NoDishes_Returns400() // US-10 AC2
    {
        HttpResponseMessage response = await Api.PlaceOrderAsync(1, 1);

        await response.ProblemAsync(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Place_TwentyOneDishes_Returns400() // US-10 AC2
    {
        (int, int)[] items = Enumerable.Range(1, 21).Select(i => (i, 1)).ToArray();

        HttpResponseMessage response = await Api.PlaceOrderAsync(1, 1, items);

        await response.ProblemAsync(HttpStatusCode.BadRequest);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(11)]
    public async Task Place_QuantityOutOfRange_Returns400(int quantity) // US-10 AC2
    {
        HttpResponseMessage response = await Api.PlaceOrderAsync(1, 1, (1, quantity));

        await response.ProblemAsync(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Place_NullItem_Returns400NotServerError() // US-10 AC2: malformed body is the client's fault
    {
        HttpResponseMessage response = await Api.PostAsync("/api/orders",
            new { customerId = 1, restaurantId = 1, items = new object?[] { null } });

        JsonElement problem = await response.ProblemAsync(HttpStatusCode.BadRequest);
        Assert.Contains("empty items are not allowed", problem.GetProperty("errors").GetProperty("Items")[0].GetString());
    }

    [Fact]
    public async Task Place_SameDishTwice_Returns400TellingToIncreaseQuantity() // US-10 AC3
    {
        HttpResponseMessage response = await Api.PlaceOrderAsync(1, 1, (5, 1), (5, 2));

        JsonElement problem = await response.ProblemAsync(HttpStatusCode.BadRequest);
        Assert.Contains("increase its quantity", problem.GetProperty("errors").GetProperty("Items")[0].GetString());
    }

    [Fact]
    public async Task Place_UnknownCustomer_Returns404() // US-10 AC4
    {
        int restaurantId = await Api.CreateRestaurantAsync();
        int dishId = await Api.AddDishAsync(restaurantId, 100m);

        HttpResponseMessage response = await Api.PlaceOrderAsync(987654, restaurantId, (dishId, 1));

        await response.ProblemAsync(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Place_UnknownRestaurant_Returns404() // US-10 AC4
    {
        int customerId = await Api.RegisterCustomerAsync();

        HttpResponseMessage response = await Api.PlaceOrderAsync(customerId, 987654, (1, 1));

        await response.ProblemAsync(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Place_ClosedRestaurant_Returns422SayingItIsClosed() // US-10 AC5, US-04 AC2
    {
        int restaurantId = await Api.CreateRestaurantAsync(open: true);
        int dishId = await Api.AddDishAsync(restaurantId, 100m);
        int customerId = await Api.RegisterCustomerAsync();
        await Api.PatchAsync($"/api/restaurants/{restaurantId}/status", new { isOpen = false });

        HttpResponseMessage response = await Api.PlaceOrderAsync(customerId, restaurantId, (dishId, 1));

        JsonElement problem = await response.ProblemAsync(HttpStatusCode.UnprocessableEntity);
        Assert.Contains("closed", problem.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Place_UnavailableAndForeignDishes_Returns422NamingEachProblemDish() // US-10 AC6, US-07 AC3
    {
        int restaurantId = await Api.CreateRestaurantAsync();
        int ok = await Api.AddDishAsync(restaurantId, 100m, "Ok Dish");
        int soldOut = await Api.AddDishAsync(restaurantId, 100m, "Sold Out Dish");
        await Api.PatchAsync($"/api/restaurants/{restaurantId}/dishes/{soldOut}/availability", new { isAvailable = false });
        int otherRestaurant = await Api.CreateRestaurantAsync();
        int foreign = await Api.AddDishAsync(otherRestaurant, 100m, "Foreign Dish");
        int customerId = await Api.RegisterCustomerAsync();

        HttpResponseMessage response = await Api.PlaceOrderAsync(customerId, restaurantId, (ok, 1), (soldOut, 1), (foreign, 1));

        JsonElement problem = await response.ProblemAsync(HttpStatusCode.UnprocessableEntity);
        int[] problemIds = problem.GetProperty("problemDishes").EnumerateArray().Select(p => p.GetProperty("dishId").GetInt32()).ToArray();
        Assert.Equal([soldOut, foreign], problemIds);
    }

    [Fact]
    public async Task Place_ClosingRestaurantLater_DoesNotAffectExistingOrders() // US-04 AC3
    {
        int restaurantId = await Api.CreateRestaurantAsync();
        int dishId = await Api.AddDishAsync(restaurantId, 100m);
        int customerId = await Api.RegisterCustomerAsync();
        int orderId = await Api.PlaceOrderAndGetIdAsync(customerId, restaurantId, (dishId, 1));

        await Api.PatchAsync($"/api/restaurants/{restaurantId}/status", new { isOpen = false });
        await (await Api.PatchAsync($"/api/orders/{orderId}/status", new { status = "Preparing" })).ShouldBe(HttpStatusCode.NoContent);

        OrderResponse order = await Api.GetAsync<OrderResponse>($"/api/orders/{orderId}");
        Assert.Equal(OrderStatus.Preparing, order.Status);
    }
}
