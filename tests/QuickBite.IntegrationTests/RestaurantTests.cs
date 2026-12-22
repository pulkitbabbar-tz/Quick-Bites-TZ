using System.Net;
using System.Net.Http.Json;
using QuickBite.Application.Common;
using QuickBite.Application.Restaurants;
using QuickBite.IntegrationTests.Infrastructure;

namespace QuickBite.IntegrationTests;

public sealed class RestaurantTests(QuickBiteApiFactory factory) : IntegrationTestBase(factory)
{
    [Fact]
    public async Task Create_ValidRestaurant_Returns201WithLocationAndStartsClosed() // US-01
    {
        HttpResponseMessage response = await Api.PostAsync("/api/restaurants", new { name = "Tiffin Box", city = "Pune" });

        await response.ShouldBe(HttpStatusCode.Created);
        RestaurantResponse created = (await response.Content.ReadFromJsonAsync<RestaurantResponse>(ApiClient.Json))!;
        Assert.False(created.IsOpen);
        Assert.Equal($"/api/restaurants/{created.Id}", response.Headers.Location!.AbsolutePath);
        Assert.True(created.JoinedAt > DateTimeOffset.UtcNow.AddMinutes(-5));

        RestaurantResponse fetched = await Api.GetAsync<RestaurantResponse>(response.Headers.Location.AbsolutePath);
        Assert.Equal("Tiffin Box", fetched.Name);
    }

    [Theory]
    [InlineData("", "Pune", "Name")]
    [InlineData("Tiffin", "", "City")]
    public async Task Create_MissingField_Returns400NamingTheField(string name, string city, string field) // US-01 AC1
    {
        HttpResponseMessage response = await Api.PostAsync("/api/restaurants", new { name, city });

        var problem = await response.ProblemAsync(HttpStatusCode.BadRequest);
        Assert.True(problem.GetProperty("errors").TryGetProperty(field, out _));
    }

    [Fact]
    public async Task Create_NameOver100Characters_Returns400() // US-01 AC1
    {
        HttpResponseMessage response = await Api.PostAsync("/api/restaurants", new { name = new string('a', 101), city = "Pune" });

        await response.ProblemAsync(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task List_FilterByCityAndOpen_ReturnsOnlyMatchesWithTotals() // US-02 AC1, AC3
    {
        string city = $"City-{Guid.NewGuid():N}"[..20];
        await Api.CreateRestaurantAsync(open: true, city: city, name: "Alpha");
        await Api.CreateRestaurantAsync(open: true, city: city, name: "Bravo");
        await Api.CreateRestaurantAsync(open: false, city: city, name: "Charlie");

        PagedResult<RestaurantSummary> open = await Api.GetAsync<PagedResult<RestaurantSummary>>(
            $"/api/restaurants?city={city.ToUpperInvariant()}&isOpen=true&pageSize=1");

        Assert.Equal(2, open.TotalCount);
        Assert.Equal(2, open.TotalPages);
        RestaurantSummary only = Assert.Single(open.Items);
        Assert.Equal("Alpha", only.Name);
    }

    [Fact]
    public async Task List_SortByNameDesc_ReturnsReverseAlphabetical() // US-02 AC2
    {
        string city = $"City-{Guid.NewGuid():N}"[..20];
        await Api.CreateRestaurantAsync(city: city, name: "Alpha");
        await Api.CreateRestaurantAsync(city: city, name: "Charlie");
        await Api.CreateRestaurantAsync(city: city, name: "Bravo");

        PagedResult<RestaurantSummary> page = await Api.GetAsync<PagedResult<RestaurantSummary>>(
            $"/api/restaurants?city={city}&sortBy=Name&sortDirection=Desc");

        Assert.Equal(["Charlie", "Bravo", "Alpha"], page.Items.Select(r => r.Name));
    }

    [Fact]
    public async Task List_SortByJoinedAt_ReturnsOldestFirst() // US-02 AC2
    {
        string city = $"City-{Guid.NewGuid():N}"[..20];
        await Api.CreateRestaurantAsync(city: city, name: "Zulu");
        await Api.CreateRestaurantAsync(city: city, name: "Alpha");

        PagedResult<RestaurantSummary> page = await Api.GetAsync<PagedResult<RestaurantSummary>>(
            $"/api/restaurants?city={city}&sortBy=JoinedAt");

        Assert.Equal(["Zulu", "Alpha"], page.Items.Select(r => r.Name));
    }

    [Theory]
    [InlineData("sortBy=rating")]
    [InlineData("sortBy=7")]
    [InlineData("sortDirection=sideways")]
    [InlineData("page=0")]
    [InlineData("pageSize=101")]
    public async Task List_InvalidQuery_Returns400(string queryString) // US-02 AC2
    {
        HttpResponseMessage response = await Api.Http.GetAsync($"/api/restaurants?{queryString}");

        await response.ProblemAsync(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Get_ShowsCountOfAvailableDishesOnly() // US-03 AC1
    {
        int restaurantId = await Api.CreateRestaurantAsync();
        await Api.AddDishAsync(restaurantId, 100m);
        await Api.AddDishAsync(restaurantId, 120m);
        int soldOut = await Api.AddDishAsync(restaurantId, 150m);
        await Api.PatchAsync($"/api/restaurants/{restaurantId}/dishes/{soldOut}/availability", new { isAvailable = false });

        RestaurantResponse restaurant = await Api.GetAsync<RestaurantResponse>($"/api/restaurants/{restaurantId}");

        Assert.Equal(2, restaurant.AvailableDishCount);
        Assert.True(restaurant.IsOpen);
    }

    [Fact]
    public async Task Get_UnknownRestaurant_Returns404ProblemDetails() // US-03 AC2
    {
        HttpResponseMessage response = await Api.Http.GetAsync("/api/restaurants/987654");

        await response.ProblemAsync(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task SetStatus_CloseThenOpen_IsReflectedAndStillListed() // US-04 AC1, AC2
    {
        string city = $"City-{Guid.NewGuid():N}"[..20];
        int id = await Api.CreateRestaurantAsync(open: true, city: city);

        await (await Api.PatchAsync($"/api/restaurants/{id}/status", new { isOpen = false })).ShouldBe(HttpStatusCode.NoContent);
        RestaurantResponse closed = await Api.GetAsync<RestaurantResponse>($"/api/restaurants/{id}");
        PagedResult<RestaurantSummary> listed = await Api.GetAsync<PagedResult<RestaurantSummary>>($"/api/restaurants?city={city}");

        Assert.False(closed.IsOpen);
        Assert.Single(listed.Items); // a closed restaurant still appears when browsing
    }

    [Fact]
    public async Task SetStatus_MissingIsOpen_Returns400() // US-04
    {
        int id = await Api.CreateRestaurantAsync();

        HttpResponseMessage response = await Api.PatchAsync($"/api/restaurants/{id}/status", new { });

        await response.ProblemAsync(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task SetStatus_UnknownRestaurant_Returns404()
    {
        HttpResponseMessage response = await Api.PatchAsync("/api/restaurants/987654/status", new { isOpen = true });

        await response.ProblemAsync(HttpStatusCode.NotFound);
    }
}
