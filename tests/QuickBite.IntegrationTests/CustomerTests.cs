using System.Net;
using System.Net.Http.Json;
using QuickBite.Application.Customers;
using QuickBite.IntegrationTests.Infrastructure;

namespace QuickBite.IntegrationTests;

public sealed class CustomerTests(QuickBiteApiFactory factory) : IntegrationTestBase(factory)
{
    [Fact]
    public async Task Register_Valid_Returns201AndRecordsJoinDate() // US-09 AC1, AC3
    {
        HttpResponseMessage response = await Api.PostAsync("/api/customers",
            new { fullName = "Asha Verma", email = $"Asha.{Guid.NewGuid():N}@Example.com", phone = "9876543210" });

        await response.ShouldBe(HttpStatusCode.Created);
        CustomerResponse customer = (await response.Content.ReadFromJsonAsync<CustomerResponse>(ApiClient.Json))!;
        Assert.Equal(customer.Email.ToLowerInvariant(), customer.Email);
        Assert.True(customer.JoinedAt > DateTimeOffset.UtcNow.AddMinutes(-5));
        Assert.Equal($"/api/customers/{customer.Id}", response.Headers.Location!.AbsolutePath);
    }

    [Theory]
    [InlineData("", "a@example.com", "9876543210", "FullName")]
    [InlineData("Asha", "not-an-email", "9876543210", "Email")]
    [InlineData("Asha", "a@example.com", "12345", "Phone")]
    [InlineData("Asha", "a@example.com", "98765432AB", "Phone")]
    public async Task Register_InvalidField_Returns400(string fullName, string email, string phone, string field) // US-09 AC1
    {
        HttpResponseMessage response = await Api.PostAsync("/api/customers", new { fullName, email, phone });

        var problem = await response.ProblemAsync(HttpStatusCode.BadRequest);
        Assert.True(problem.GetProperty("errors").TryGetProperty(field, out _));
    }

    [Fact]
    public async Task Register_SameEmailDifferentCase_Returns409() // US-09 AC2
    {
        string local = Guid.NewGuid().ToString("N");
        await Api.RegisterCustomerAsync($"{local}@example.com");

        HttpResponseMessage response = await Api.PostAsync("/api/customers",
            new { fullName = "Someone Else", email = $"{local.ToUpperInvariant()}@EXAMPLE.COM", phone = "9000000000" });

        await response.ProblemAsync(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Register_SameEmailAtTheSameMoment_OnlyOneSucceeds() // US-09 AC2 under concurrency
    {
        string email = $"{Guid.NewGuid():N}@example.com";
        object body = new { fullName = "Racer", email, phone = "9000000000" };

        HttpResponseMessage[] responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => Api.PostAsync("/api/customers", body)));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Created);
        Assert.All(responses.Where(r => r.StatusCode != HttpStatusCode.Created),
            r => Assert.Equal(HttpStatusCode.Conflict, r.StatusCode));
    }

    [Fact]
    public async Task Get_UnknownCustomer_Returns404()
    {
        HttpResponseMessage response = await Api.Http.GetAsync("/api/customers/987654");

        await response.ProblemAsync(HttpStatusCode.NotFound);
    }
}
