using System.Net;
using System.Net.Http.Json;
using QuickBite.Application.Common;
using QuickBite.Application.Menu;
using QuickBite.IntegrationTests.Infrastructure;

namespace QuickBite.IntegrationTests;

/// <summary>US-15 (Sprint 2): vegetarian dishes.</summary>
public sealed class VegetarianDishTests(QuickBiteApiFactory factory) : IntegrationTestBase(factory)
{
    [Fact]
    public async Task AddDish_MarkedVegetarian_IsShownAsVegetarian() // AC1
    {
        int restaurantId = await Api.CreateRestaurantAsync();

        HttpResponseMessage response = await Api.PostAsync($"/api/restaurants/{restaurantId}/dishes",
            new { name = "Dal Makhani", price = 220m, category = "MainCourse", isVegetarian = true });

        await response.ShouldBe(HttpStatusCode.Created);
        Assert.True((await response.Content.ReadFromJsonAsync<DishResponse>(ApiClient.Json))!.IsVegetarian);
    }

    [Fact]
    public async Task AddDish_WithoutFlag_IsNotVegetarian() // AC1 (optional field)
    {
        int restaurantId = await Api.CreateRestaurantAsync();
        int dishId = await Api.AddDishAsync(restaurantId, 300m, "Mutton Rogan Josh");

        DishResponse dish = await Api.GetAsync<DishResponse>($"/api/restaurants/{restaurantId}/dishes/{dishId}");

        Assert.False(dish.IsVegetarian);
    }

    [Fact]
    public async Task EditDish_CanMarkItVegetarian() // AC1
    {
        int restaurantId = await Api.CreateRestaurantAsync();
        int dishId = await Api.AddDishAsync(restaurantId, 150m, "Aloo Tikki");

        await (await Api.PutAsync($"/api/restaurants/{restaurantId}/dishes/{dishId}",
            new { name = "Aloo Tikki", price = 150m, category = "Starter", isVegetarian = true })).ShouldBe(HttpStatusCode.NoContent);

        Assert.True((await Api.GetAsync<DishResponse>($"/api/restaurants/{restaurantId}/dishes/{dishId}")).IsVegetarian);
    }

    [Fact]
    public async Task Menu_VegetarianOnly_ReturnsOnlyVegetarianDishes() // AC3
    {
        int restaurantId = await Api.CreateRestaurantAsync();
        await Api.PostAsync($"/api/restaurants/{restaurantId}/dishes", new { name = "Palak Paneer", price = 240m, category = "MainCourse", isVegetarian = true });
        await Api.PostAsync($"/api/restaurants/{restaurantId}/dishes", new { name = "Butter Chicken", price = 380m, category = "MainCourse", isVegetarian = false });
        await Api.PostAsync($"/api/restaurants/{restaurantId}/dishes", new { name = "Masala Chai", price = 30m, category = "Beverage", isVegetarian = true });

        PagedResult<DishResponse> menu = await Api.GetAsync<PagedResult<DishResponse>>(
            $"/api/restaurants/{restaurantId}/dishes?vegetarianOnly=true&sortBy=Name");

        Assert.Equal(["Masala Chai", "Palak Paneer"], menu.Items.Select(d => d.Name));
        Assert.All(menu.Items, d => Assert.True(d.IsVegetarian));
    }
}
