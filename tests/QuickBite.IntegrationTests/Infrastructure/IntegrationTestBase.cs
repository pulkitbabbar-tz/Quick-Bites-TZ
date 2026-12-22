namespace QuickBite.IntegrationTests.Infrastructure;

[Collection(ApiCollection.Name)]
public abstract class IntegrationTestBase(QuickBiteApiFactory factory)
{
    protected ApiClient Api { get; } = new(factory.CreateClient());
}
