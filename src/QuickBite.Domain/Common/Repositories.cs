using QuickBite.Domain.Customers;
using QuickBite.Domain.Orders;
using QuickBite.Domain.Restaurants;

namespace QuickBite.Domain.Common;

// Repository = "a collection of entities you can load and add to". The domain says WHAT it needs;
// Infrastructure decides HOW (EF Core + PostgreSQL). One repository per aggregate, no generic
// IRepository<T>, and only the methods the use cases actually call.
// These are used for WRITES. Read-only screens use projection queries instead (see Application/Queries).

public interface IRestaurantRepository
{
    Task<Restaurant?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<bool> ExistsAsync(int id, CancellationToken cancellationToken);
    void Add(Restaurant restaurant);
}

public interface IDishRepository
{
    /// <summary>Returns the dish only if it belongs to the given restaurant.</summary>
    Task<Dish?> GetAsync(int restaurantId, int dishId, CancellationToken cancellationToken);

    /// <summary>Loads many dishes in ONE query (WHERE Id IN (...)), used when placing an order.</summary>
    Task<IReadOnlyList<Dish>> GetByIdsAsync(IReadOnlyCollection<int> dishIds, CancellationToken cancellationToken);

    void Add(Dish dish);
}

public interface ICustomerRepository
{
    Task<bool> ExistsAsync(int id, CancellationToken cancellationToken);
    Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken cancellationToken);
    void Add(Customer customer);
}

public interface IOrderRepository
{
    Task<Order?> GetByIdAsync(int id, CancellationToken cancellationToken);
    void Add(Order order);
}
