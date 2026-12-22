using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using QuickBite.Application.Common;
using QuickBite.Application.Customers;
using QuickBite.Application.Orders;
using QuickBite.Application.Menu;
using QuickBite.Application.Restaurants;
using QuickBite.Domain.Common;
using QuickBite.Infrastructure.Persistence;
using QuickBite.Infrastructure.Persistence.Repositories;
using QuickBite.Infrastructure.Queries;

namespace QuickBite.Infrastructure;

public static class DependencyInjection
{
    public const string ConnectionStringName = "QuickBite";

    /// <summary>Registers everything that talks to PostgreSQL. Called once from Program.cs.</summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        string connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException($"Connection string '{ConnectionStringName}' is missing.");

        // AddDbContext registers the context as SCOPED (one per HTTP request).
        services.AddDbContext<QuickBiteDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<QuickBiteDbContext>());

        // Write side: repositories (load entity -> call its method -> save).
        services.AddScoped<IRestaurantRepository, RestaurantRepository>();
        services.AddScoped<IDishRepository, DishRepository>();
        services.AddScoped<ICustomerRepository, CustomerRepository>();
        services.AddScoped<IOrderRepository, OrderRepository>();

        // Read side: projection queries straight into DTOs.
        services.AddScoped<IRestaurantQueries, RestaurantQueries>();
        services.AddScoped<IMenuQueries, MenuQueries>();
        services.AddScoped<ICustomerQueries, CustomerQueries>();
        services.AddScoped<IOrderQueries, OrderQueries>();

        return services;
    }
}
