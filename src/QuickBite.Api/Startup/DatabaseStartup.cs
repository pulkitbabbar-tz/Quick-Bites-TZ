using Microsoft.EntityFrameworkCore;
using QuickBite.Infrastructure.Persistence;

namespace QuickBite.Api.Startup;

/// <summary>
/// Optional start-up work, switched on by configuration (see appsettings.Development.json):
///   Database:ApplyMigrationsOnStartup  - create / upgrade the schema with the EF migrations
///   Database:SeedSampleData            - insert the sample restaurants, dishes, customers and orders once
/// Both are ON for local development (so a fresh clone just runs) and OFF by default elsewhere.
/// In a real production deployment, migrations would run as a separate deployment step instead.
/// </summary>
public static class DatabaseStartup
{
    public static async Task InitialiseDatabaseAsync(this WebApplication app)
    {
        bool migrate = app.Configuration.GetValue<bool>("Database:ApplyMigrationsOnStartup");
        bool seed = app.Configuration.GetValue<bool>("Database:SeedSampleData");
        if (!migrate && !seed)
        {
            return;
        }

        using IServiceScope scope = app.Services.CreateScope();
        QuickBiteDbContext db = scope.ServiceProvider.GetRequiredService<QuickBiteDbContext>();

        if (migrate)
        {
            await db.Database.MigrateAsync(); // applies only migrations not yet in __EFMigrationsHistory
        }

        if (seed)
        {
            TimeProvider clock = scope.ServiceProvider.GetRequiredService<TimeProvider>();
            await DbSeeder.SeedAsync(db, clock.GetUtcNow());
        }
    }
}
