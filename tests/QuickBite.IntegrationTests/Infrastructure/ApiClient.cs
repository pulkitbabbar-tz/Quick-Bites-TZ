using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace QuickBite.IntegrationTests.Infrastructure;

/// <summary>
/// Small helpers so tests read like the user stories. Each helper creates fresh data with unique values,
/// so tests never depend on each other or on sample data.
/// </summary>
public sealed class ApiClient(HttpClient http)
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public HttpClient Http { get; } = http;

    public Task<HttpResponseMessage> PostAsync(string url, object body) => Http.PostAsJsonAsync(url, body, Json);
    public Task<HttpResponseMessage> PutAsync(string url, object body) => Http.PutAsJsonAsync(url, body, Json);
    public Task<HttpResponseMessage> PatchAsync(string url, object body) => Http.PatchAsJsonAsync(url, body, Json);

    public async Task<T> GetAsync<T>(string url)
    {
        HttpResponseMessage response = await Http.GetAsync(url);
        await response.ShouldBe(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<T>(Json))!;
    }

    public async Task<int> CreateRestaurantAsync(bool open = true, string? city = null, string? name = null)
    {
        HttpResponseMessage response = await PostAsync("/api/restaurants",
            new { name = name ?? $"Restaurant {Guid.NewGuid():N}"[..30], city = city ?? "Pune" });
        await response.ShouldBe(HttpStatusCode.Created);
        int id = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();

        if (open)
        {
            (await PatchAsync($"/api/restaurants/{id}/status", new { isOpen = true })).EnsureSuccessStatusCode();
        }

        return id;
    }

    public async Task<int> AddDishAsync(int restaurantId, decimal price, string name = "Dish", string category = "MainCourse")
    {
        HttpResponseMessage response = await PostAsync($"/api/restaurants/{restaurantId}/dishes",
            new { name, description = (string?)null, price, category });
        await response.ShouldBe(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
    }

    public async Task<int> RegisterCustomerAsync(string? email = null)
    {
        HttpResponseMessage response = await PostAsync("/api/customers", new
        {
            fullName = "Test Customer",
            email = email ?? $"{Guid.NewGuid():N}@example.com",
            phone = "9876543210"
        });
        await response.ShouldBe(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
    }

    public Task<HttpResponseMessage> PlaceOrderAsync(int customerId, int restaurantId, params (int DishId, int Quantity)[] items) =>
        PostAsync("/api/orders", new
        {
            customerId,
            restaurantId,
            items = items.Select(i => new { dishId = i.DishId, quantity = i.Quantity })
        });

    public async Task<int> PlaceOrderAndGetIdAsync(int customerId, int restaurantId, params (int DishId, int Quantity)[] items)
    {
        HttpResponseMessage response = await PlaceOrderAsync(customerId, restaurantId, items);
        await response.ShouldBe(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
    }
}

public static class HttpAssertions
{
    /// <summary>Asserts the status code and, on failure, shows the response body to make the reason obvious.</summary>
    public static async Task ShouldBe(this HttpResponseMessage response, HttpStatusCode expected)
    {
        if (response.StatusCode != expected)
        {
            string body = await response.Content.ReadAsStringAsync();
            Assert.Fail($"Expected {(int)expected} {expected} but got {(int)response.StatusCode} {response.StatusCode}. Body: {body}");
        }
    }

    /// <summary>Reads a ProblemDetails body and checks it is a proper RFC 9457 error with a traceId.</summary>
    public static async Task<JsonElement> ProblemAsync(this HttpResponseMessage response, HttpStatusCode expected)
    {
        await response.ShouldBe(expected);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        JsonElement problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal((int)expected, problem.GetProperty("status").GetInt32());
        Assert.True(problem.TryGetProperty("traceId", out _), "ProblemDetails should carry a traceId");
        return problem;
    }
}
