using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;

namespace QuickBite.IntegrationTests.Infrastructure;

/// <summary>
/// Boots the REAL API (Program.cs: routing, validation, DI, exception handler, EF Core) in memory, against a
/// throwaway PostgreSQL 17 container started by Testcontainers. Nothing is faked: the same migrations that
/// production uses build the schema. Docker must be running.
/// </summary>
public sealed class QuickBiteApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:17").Build();

    public async Task InitializeAsync()
    {
        await _database.StartAsync();
        _ = Server; // build the app now: start-up applies the migrations to the empty container
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:QuickBite", _database.GetConnectionString());
        builder.UseSetting("Database:ApplyMigrationsOnStartup", "true");
        builder.UseSetting("Database:SeedSampleData", "false"); // every test creates its own data
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await _database.DisposeAsync();
        await base.DisposeAsync();
    }
}

/// <summary>One container shared by every test class in the "api" collection (faster than one per class).</summary>
[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<QuickBiteApiFactory>
{
    public const string Name = "api";
}
