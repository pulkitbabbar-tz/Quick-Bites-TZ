using Microsoft.EntityFrameworkCore;
using QuickBite.Domain.Customers;
using QuickBite.Domain.Orders;
using QuickBite.Domain.Restaurants;

namespace QuickBite.Infrastructure.Persistence;

/// <summary>
/// Sample data so a fresh clone has something to try (brief: "come with sample restaurants, dishes and
/// customers"). Idempotent: if any restaurant exists it does nothing, so it is safe on every start-up.
/// Everything is created through the domain methods, so the sample data obeys the same rules as real data.
/// </summary>
public static class DbSeeder
{
    public static async Task SeedAsync(QuickBiteDbContext db, DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        if (await db.Restaurants.AnyAsync(cancellationToken))
        {
            return;
        }

        // Restaurants (3 cities, one closed)
        Restaurant spiceRoute = Restaurant.Create("Spice Route", "Bengaluru", now.AddDays(-60));
        Restaurant dilliDarbar = Restaurant.Create("Dilli Darbar", "Delhi", now.AddDays(-45));
        Restaurant coastalCurry = Restaurant.Create("Coastal Curry House", "Mumbai", now.AddDays(-30));
        Restaurant midnightMomos = Restaurant.Create("Midnight Momos", "Bengaluru", now.AddDays(-10));
        spiceRoute.Open();
        dilliDarbar.Open();
        coastalCurry.Open();
        midnightMomos.Open(); // opened for the sample orders below, closed at the end
        db.Restaurants.AddRange(spiceRoute, dilliDarbar, coastalCurry, midnightMomos);
        await db.SaveChangesAsync(cancellationToken); // restaurants need ids before dishes can point to them

        // Menus (every category, one dish off sale)
        Dish masalaDosa = Dish.Create(spiceRoute.Id, "Masala Dosa", "Crispy rice crepe with spiced potato filling", 120m, DishCategory.MainCourse, isVegetarian: true);
        Dish idliSambar = Dish.Create(spiceRoute.Id, "Idli Sambar", "Steamed rice cakes with lentil stew", 80m, DishCategory.Starter, isVegetarian: true);
        Dish filterCoffee = Dish.Create(spiceRoute.Id, "Filter Coffee", null, 40m, DishCategory.Beverage, isVegetarian: true);
        Dish payasam = Dish.Create(spiceRoute.Id, "Payasam", "Rice and jaggery pudding", 90m, DishCategory.Dessert, isVegetarian: true);

        Dish butterChicken = Dish.Create(dilliDarbar.Id, "Butter Chicken", "Chicken in a creamy tomato gravy", 380m, DishCategory.MainCourse);
        Dish paneerTikka = Dish.Create(dilliDarbar.Id, "Paneer Tikka", "Char-grilled cottage cheese", 260m, DishCategory.Starter, isVegetarian: true);
        Dish garlicNaan = Dish.Create(dilliDarbar.Id, "Garlic Naan", null, 60m, DishCategory.MainCourse, isVegetarian: true);
        Dish gulabJamun = Dish.Create(dilliDarbar.Id, "Gulab Jamun", "Two pieces, served warm", 99.50m, DishCategory.Dessert, isVegetarian: true);
        Dish sweetLassi = Dish.Create(dilliDarbar.Id, "Sweet Lassi", null, 75m, DishCategory.Beverage, isVegetarian: true);

        Dish fishCurry = Dish.Create(coastalCurry.Id, "Goan Fish Curry", "Kingfish in coconut gravy", 420m, DishCategory.MainCourse);
        Dish prawnFry = Dish.Create(coastalCurry.Id, "Prawn Rava Fry", null, 450m, DishCategory.Starter);
        Dish solKadhi = Dish.Create(coastalCurry.Id, "Sol Kadhi", "Kokum and coconut milk drink", 70m, DishCategory.Beverage, isVegetarian: true);
        Dish bebinca = Dish.Create(coastalCurry.Id, "Bebinca", "Layered Goan dessert", 150m, DishCategory.Dessert);

        Dish vegMomos = Dish.Create(midnightMomos.Id, "Veg Steamed Momos", "Eight pieces with chilli chutney", 140m, DishCategory.Starter, isVegetarian: true);
        Dish chickenThukpa = Dish.Create(midnightMomos.Id, "Chicken Thukpa", "Tibetan noodle soup", 220m, DishCategory.MainCourse);
        Dish lemonIcedTea = Dish.Create(midnightMomos.Id, "Lemon Iced Tea", null, 90m, DishCategory.Beverage, isVegetarian: true);

        prawnFry.SetAvailability(false); // sold out today: shows up in the menu but cannot be ordered

        db.Dishes.AddRange(masalaDosa, idliSambar, filterCoffee, payasam,
            butterChicken, paneerTikka, garlicNaan, gulabJamun, sweetLassi,
            fishCurry, prawnFry, solKadhi, bebinca,
            vegMomos, chickenThukpa, lemonIcedTea);

        // Customers
        Customer asha = Customer.Register("Asha Verma", "asha.verma@example.com", "9876543210", now.AddDays(-20));
        Customer rohan = Customer.Register("Rohan Mehta", "rohan.mehta@example.com", "9123456780", now.AddDays(-15));
        Customer neha = Customer.Register("Neha Kapoor", "neha.kapoor@example.com", "9988776655", now.AddDays(-5));
        db.Customers.AddRange(asha, rohan, neha);
        await db.SaveChangesAsync(cancellationToken);

        // A few orders in different statuses, so history and the lifecycle can be tried straight away.
        DeliveryFeePolicy fee = new(40m, 500m);
        Dish[] allDishes = [masalaDosa, idliSambar, filterCoffee, payasam, butterChicken, paneerTikka, garlicNaan,
            gulabJamun, sweetLassi, fishCurry, prawnFry, solKadhi, bebinca, vegMomos, chickenThukpa, lemonIcedTea];

        Order delivered = Order.Place(rohan.Id, dilliDarbar,
            [new OrderLine(butterChicken.Id, 1), new OrderLine(garlicNaan.Id, 2), new OrderLine(sweetLassi.Id, 1)],
            allDishes, fee, now.AddDays(-3)); // 575 -> free delivery
        delivered.MoveTo(OrderStatus.Preparing, now.AddDays(-3).AddMinutes(5));
        delivered.MoveTo(OrderStatus.OutForDelivery, now.AddDays(-3).AddMinutes(30));
        delivered.MoveTo(OrderStatus.Delivered, now.AddDays(-3).AddMinutes(55));

        Order cancelled = Order.Place(neha.Id, coastalCurry,
            [new OrderLine(fishCurry.Id, 1)], allDishes, fee, now.AddDays(-2)); // 420 + 40
        cancelled.Cancel("Ordered from the wrong restaurant", now.AddDays(-2).AddMinutes(3));

        Order preparing = Order.Place(asha.Id, dilliDarbar,
            [new OrderLine(paneerTikka.Id, 1), new OrderLine(gulabJamun.Id, 2)], allDishes, fee, now.AddDays(-1)); // 459 + 40
        preparing.MoveTo(OrderStatus.Preparing, now.AddDays(-1).AddMinutes(4));

        Order placed = Order.Place(asha.Id, spiceRoute,
            [new OrderLine(masalaDosa.Id, 2), new OrderLine(filterCoffee.Id, 2)], allDishes, fee, now.AddHours(-1)); // 320 + 40

        Order lateNight = Order.Place(rohan.Id, midnightMomos,
            [new OrderLine(vegMomos.Id, 2), new OrderLine(lemonIcedTea.Id, 1)], allDishes, fee, now.AddDays(-4)); // 370 + 40
        lateNight.MoveTo(OrderStatus.Preparing, now.AddDays(-4).AddMinutes(2));
        lateNight.MoveTo(OrderStatus.OutForDelivery, now.AddDays(-4).AddMinutes(20));
        lateNight.MoveTo(OrderStatus.Delivered, now.AddDays(-4).AddMinutes(40));

        midnightMomos.Close(); // closed now: still listed, but new orders are refused (US-04)

        db.Orders.AddRange(delivered, cancelled, preparing, placed, lateNight);
        await db.SaveChangesAsync(cancellationToken);
    }
}
