using System.Reflection;
using QuickBite.Domain.Common;
using QuickBite.Domain.Orders;
using QuickBite.Domain.Restaurants;

namespace QuickBite.UnitTests;

/// <summary>
/// Builders for test objects. Ids are normally assigned by the database; in unit tests (no database)
/// we set them through reflection so we can build realistic restaurants and dishes.
/// </summary>
internal static class TestData
{
    public static readonly DateTimeOffset Now = new(2026, 12, 22, 12, 0, 0, TimeSpan.Zero);
    public static readonly DeliveryFeePolicy DefaultFee = new(40m, 500m);

    public static T WithId<T>(this T entity, int id) where T : Entity
    {
        typeof(Entity).GetProperty(nameof(Entity.Id), BindingFlags.Instance | BindingFlags.Public)!.SetValue(entity, id);
        return entity;
    }

    public static Restaurant OpenRestaurant(int id = 1)
    {
        Restaurant restaurant = Restaurant.Create("Spice Route", "Bengaluru", Now).WithId(id);
        restaurant.Open();
        return restaurant;
    }

    public static Dish Dish(int id, int restaurantId, decimal price, string name = "Dish", bool available = true)
    {
        Dish dish = global::QuickBite.Domain.Restaurants.Dish.Create(restaurantId, name, null, price, DishCategory.MainCourse).WithId(id);
        dish.SetAvailability(available);
        return dish;
    }

    /// <summary>An order with one line of the given subtotal, placed at <see cref="Now"/>.</summary>
    public static Order PlacedOrder(decimal subtotal = 100m)
    {
        Restaurant restaurant = OpenRestaurant();
        Dish dish = Dish(10, restaurant.Id, subtotal);
        return Order.Place(1, restaurant, [new OrderLine(10, 1)], [dish], DefaultFee, Now);
    }
}
