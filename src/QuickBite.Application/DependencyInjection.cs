using Microsoft.Extensions.DependencyInjection;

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
        return services;
    }
}
