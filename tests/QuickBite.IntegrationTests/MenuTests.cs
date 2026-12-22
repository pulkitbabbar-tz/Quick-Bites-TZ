using System.Net;
using System.Net.Http.Json;
using QuickBite.Application.Common;
using QuickBite.Application.Menu;
using QuickBite.Application.Orders;
using QuickBite.Domain.Restaurants;
using QuickBite.IntegrationTests.Infrastructure;

namespace QuickBite.IntegrationTests;

public sealed class MenuTests(QuickBiteApiFactory factory) : IntegrationTestBase(factory)
{
    [Fact]
    public async Task AddDish_Valid_Returns201AvailableByDefault() // US-05 AC1, AC3
    {
        int restaurantId = await Api.CreateRestaurantAsync();

        HttpResponseMessage response = await Api.PostAsync($"/api/restaurants/{restaurantId}/dishes",
            new { name = "Poha", description = "Flattened rice", price = 45.50m, category = "Starter" });

        await response.ShouldBe(HttpStatusCode.Created);
        DishResponse dish = (await response.Content.ReadFromJsonAsync<DishResponse>(ApiClient.Json))!;
        Assert.True(dish.IsAvailable);
        Assert.Equal(45.50m, dish.Price);
        Assert.Equal(DishCategory.Starter, dish.Category);
        Assert.Equal($"/api/restaurants/{restaurantId}/dishes/{dish.Id}", response.Headers.Location!.AbsolutePath);
    }

    [Theory]
    [InlineData(0, "Starter", "Price")]
    [InlineData(10000.01, "Starter", "Price")]
    [InlineData(12.345, "Starter", "Price")]
    [InlineData(100, "Snack", null)]
    public async Task AddDish_InvalidPriceOrCategory_Returns400(double price, string category, string? field) // US-05 AC1, AC2
    {
        int restaurantId = await Api.CreateRestaurantAsync();

        HttpResponseMessage response = await Api.PostAsync($"/api/restaurants/{restaurantId}/dishes",
            new { name = "Poha", price = (decimal)price, category });

        var problem = await response.ProblemAsync(HttpStatusCode.BadRequest);
        if (field is not null)
        {
            Assert.True(problem.GetProperty("errors").TryGetProperty(field, out _));
        }
    }

    [Fact]
    public async Task AddDish_DescriptionOver500_Returns400() // US-05 AC1
    {
        int restaurantId = await Api.CreateRestaurantAsync();

        HttpResponseMessage response = await Api.PostAsync($"/api/restaurants/{restaurantId}/dishes",
            new { name = "Poha", description = new string('d', 501), price = 50m, category = "Starter" });

        await response.ProblemAsync(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task AddDish_UnknownRestaurant_Returns404() // US-05 AC4
    {
        HttpResponseMessage response = await Api.PostAsync("/api/restaurants/987654/dishes",
            new { name = "Poha", price = 50m, category = "Starter" });

        await response.ProblemAsync(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task UpdateDish_NewValues_AreSavedButPastOrdersKeepTheirSnapshot() // US-06 AC1, AC2
    {
        int restaurantId = await Api.CreateRestaurantAsync();
        int dishId = await Api.AddDishAsync(restaurantId, 120m, "Masala Dosa");
        int customerId = await Api.RegisterCustomerAsync();
        int orderId = await Api.PlaceOrderAndGetIdAsync(customerId, restaurantId, (dishId, 2));

        HttpResponseMessage update = await Api.PutAsync($"/api/restaurants/{restaurantId}/dishes/{dishId}",
            new { name = "Ghee Roast Dosa", price = 180m, category = "MainCourse" });

        await update.ShouldBe(HttpStatusCode.NoContent);
        DishResponse dish = await Api.GetAsync<DishResponse>($"/api/restaurants/{restaurantId}/dishes/{dishId}");
        Assert.Equal("Ghee Roast Dosa", dish.Name);
        Assert.Equal(180m, dish.Price);

        OrderResponse order = await Api.GetAsync<OrderResponse>($"/api/orders/{orderId}");
        OrderItemResponse line = Assert.Single(order.Items);
        Assert.Equal("Masala Dosa", line.DishName);
        Assert.Equal(120m, line.UnitPrice);
        Assert.Equal(240m, order.Subtotal);
    }

    [Fact]
    public async Task UpdateDish_InvalidPrice_Returns400() // US-06 AC1
    {
        int restaurantId = await Api.CreateRestaurantAsync();
        int dishId = await Api.AddDishAsync(restaurantId, 120m);

        HttpResponseMessage response = await Api.PutAsync($"/api/restaurants/{restaurantId}/dishes/{dishId}",
            new { name = "Dosa", price = 0m, category = "MainCourse" });

        await response.ProblemAsync(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task UpdateDish_DishOfAnotherRestaurant_Returns404()
    {
        int restaurantA = await Api.CreateRestaurantAsync();
        int restaurantB = await Api.CreateRestaurantAsync();
        int dishOfB = await Api.AddDishAsync(restaurantB, 100m);

        HttpResponseMessage response = await Api.PutAsync($"/api/restaurants/{restaurantA}/dishes/{dishOfB}",
            new { name = "Dosa", price = 10m, category = "MainCourse" });

        await response.ProblemAsync(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task SetAvailability_OffThenOn_TogglesAndDishIsNeverDeleted() // US-07 AC1, AC2
    {
        int restaurantId = await Api.CreateRestaurantAsync();
        int dishId = await Api.AddDishAsync(restaurantId, 100m);

        await (await Api.PatchAsync($"/api/restaurants/{restaurantId}/dishes/{dishId}/availability", new { isAvailable = false }))
            .ShouldBe(HttpStatusCode.NoContent);
        DishResponse off = await Api.GetAsync<DishResponse>($"/api/restaurants/{restaurantId}/dishes/{dishId}");

        await Api.PatchAsync($"/api/restaurants/{restaurantId}/dishes/{dishId}/availability", new { isAvailable = true });
        DishResponse on = await Api.GetAsync<DishResponse>($"/api/restaurants/{restaurantId}/dishes/{dishId}");

        Assert.False(off.IsAvailable);
        Assert.True(on.IsAvailable);
    }

    [Fact]
    public async Task Menu_FiltersBySortsAndPages() // US-08 AC1-AC3
    {
        int restaurantId = await Api.CreateRestaurantAsync();
        await Api.AddDishAsync(restaurantId, 300m, "Biryani", "MainCourse");
        await Api.AddDishAsync(restaurantId, 120m, "Dal", "MainCourse");
        await Api.AddDishAsync(restaurantId, 200m, "Paneer", "MainCourse");
        await Api.AddDishAsync(restaurantId, 90m, "Kheer", "Dessert");
        int soldOut = await Api.AddDishAsync(restaurantId, 150m, "Kofta", "MainCourse");
        await Api.PatchAsync($"/api/restaurants/{restaurantId}/dishes/{soldOut}/availability", new { isAvailable = false });

        PagedResult<DishResponse> page = await Api.GetAsync<PagedResult<DishResponse>>(
            $"/api/restaurants/{restaurantId}/dishes?category=MainCourse&maxPrice=250&availableOnly=true&sortBy=Price&sortDirection=Desc&pageSize=1");

        Assert.Equal(2, page.TotalCount); // Paneer 200, Dal 120 (Biryani too expensive, Kofta unavailable, Kheer a dessert)
        Assert.Equal(2, page.TotalPages);
        Assert.Equal("Paneer", Assert.Single(page.Items).Name);

        PagedResult<DishResponse> byName = await Api.GetAsync<PagedResult<DishResponse>>(
            $"/api/restaurants/{restaurantId}/dishes?sortBy=Name");
        Assert.Equal(["Biryani", "Dal", "Kheer", "Kofta", "Paneer"], byName.Items.Select(d => d.Name));
    }

    [Fact]
    public async Task Menu_UnsupportedSortField_Returns400() // US-08 AC2
    {
        int restaurantId = await Api.CreateRestaurantAsync();

        HttpResponseMessage response = await Api.Http.GetAsync($"/api/restaurants/{restaurantId}/dishes?sortBy=calories");

        await response.ProblemAsync(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Menu_UnknownRestaurant_Returns404() // US-08 AC4
    {
        HttpResponseMessage response = await Api.Http.GetAsync("/api/restaurants/987654/dishes");

        await response.ProblemAsync(HttpStatusCode.NotFound);
    }
}
