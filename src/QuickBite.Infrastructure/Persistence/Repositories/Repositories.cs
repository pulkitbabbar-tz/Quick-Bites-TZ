using Microsoft.EntityFrameworkCore;
using QuickBite.Domain.Common;
using QuickBite.Domain.Customers;
using QuickBite.Domain.Orders;
using QuickBite.Domain.Restaurants;

namespace QuickBite.Infrastructure.Persistence.Repositories;

// Write-side repositories. Entities loaded here are TRACKED: the handler changes them through
// their methods and one SaveChangesAsync writes only the changed columns.

internal sealed class RestaurantRepository(QuickBiteDbContext db) : IRestaurantRepository
{
    public Task<Restaurant?> GetByIdAsync(int id, CancellationToken cancellationToken)
        => db.Restaurants.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public Task<bool> ExistsAsync(int id, CancellationToken cancellationToken)
        => db.Restaurants.AnyAsync(r => r.Id == id, cancellationToken);

    public void Add(Restaurant restaurant) => db.Restaurants.Add(restaurant);
}

internal sealed class DishRepository(QuickBiteDbContext db) : IDishRepository
{
    public Task<Dish?> GetAsync(int restaurantId, int dishId, CancellationToken cancellationToken)
        => db.Dishes.FirstOrDefaultAsync(d => d.Id == dishId && d.RestaurantId == restaurantId, cancellationToken);

    public async Task<IReadOnlyList<Dish>> GetByIdsAsync(IReadOnlyCollection<int> dishIds, CancellationToken cancellationToken)
        => await db.Dishes.Where(d => dishIds.Contains(d.Id)).ToListAsync(cancellationToken); // one query: WHERE "Id" = ANY(@ids)

    public void Add(Dish dish) => db.Dishes.Add(dish);
}

internal sealed class CustomerRepository(QuickBiteDbContext db) : ICustomerRepository
{
    public Task<bool> ExistsAsync(int id, CancellationToken cancellationToken)
        => db.Customers.AnyAsync(c => c.Id == id, cancellationToken);

    public Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken cancellationToken)
        => db.Customers.AnyAsync(c => c.Email == normalizedEmail, cancellationToken);

    public void Add(Customer customer) => db.Customers.Add(customer);
}

internal sealed class OrderRepository(QuickBiteDbContext db) : IOrderRepository
{
    // Status changes don't need the lines, so they are not loaded here.
    public Task<Order?> GetByIdAsync(int id, CancellationToken cancellationToken)
        => db.Orders.FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

    public void Add(Order order) => db.Orders.Add(order);
}
