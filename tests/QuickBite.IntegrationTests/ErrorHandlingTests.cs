using System.Net;
using QuickBite.IntegrationTests.Infrastructure;

namespace QuickBite.IntegrationTests;

public sealed class ErrorHandlingTests(QuickBiteApiFactory factory) : IntegrationTestBase(factory)
{
    [Fact]
    public async Task UnknownRoute_Returns404ProblemDetails()
    {
        HttpResponseMessage response = await Api.Http.GetAsync("/api/nothing-here");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task MalformedJson_Returns400WithoutLeakingTypeNames()
    {
        using StringContent content = new("{ \"name\": ", System.Text.Encoding.UTF8, "application/json");

        HttpResponseMessage response = await Api.Http.PostAsync("/api/restaurants", content);

        await response.ProblemAsync(HttpStatusCode.BadRequest);
        Assert.DoesNotContain("System.", await response.Content.ReadAsStringAsync());
    }
}
