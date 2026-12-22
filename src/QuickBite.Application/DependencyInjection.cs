using Microsoft.Extensions.DependencyInjection;
using QuickBite.Application.Customers;
using QuickBite.Application.Menu;
using QuickBite.Application.Orders;
using QuickBite.Application.Restaurants;

namespace QuickBite.Application;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the use-case handlers. Each one is a plain class with one job (no MediatR):
    /// the controller asks for the handler it needs in its action and calls HandleAsync.
    /// Scoped = one instance per HTTP request, matching the DbContext they depend on.
    /// </summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Restaurants (US-01, US-04)
        services.AddScoped<CreateRestaurantHandler>();
        services.AddScoped<SetRestaurantStatusHandler>();

        // Menu (US-05, US-06, US-07)
        services.AddScoped<AddDishHandler>();
        services.AddScoped<UpdateDishHandler>();
        services.AddScoped<SetDishAvailabilityHandler>();

        // Customers (US-09)
        services.AddScoped<RegisterCustomerHandler>();

        // Orders (US-10, US-13, US-14)
        services.AddScoped<PlaceOrderHandler>();
        services.AddScoped<ChangeOrderStatusHandler>();
        services.AddScoped<CancelOrderHandler>();

        return services;
    }
}
