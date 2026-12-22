using Microsoft.EntityFrameworkCore;
using QuickBite.Application.Common;
using QuickBite.Domain.Customers;
using QuickBite.Domain.Orders;
using QuickBite.Domain.Restaurants;

namespace QuickBite.Infrastructure.Persistence;

/// <summary>
/// The EF Core "session" with PostgreSQL. Registered as SCOPED: one instance per HTTP request,
/// never shared between requests (DbContext is not thread-safe).
/// Table rules live in Configurations/*.cs, one file per entity.
/// </summary>
public sealed class QuickBiteDbContext : DbContext, IUnitOfWork
{
    public QuickBiteDbContext(DbContextOptions<QuickBiteDbContext> options) : base(options)
    {
    }

    public DbSet<Restaurant> Restaurants => Set<Restaurant>();
    public DbSet<Dish> Dishes => Set<Dish>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(QuickBiteDbContext).Assembly);
    }

    async Task IUnitOfWork.SaveChangesAsync(CancellationToken cancellationToken)
    {
        await SaveChangesAsync(cancellationToken);
    }
}
