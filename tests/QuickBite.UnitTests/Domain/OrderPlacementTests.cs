using QuickBite.Domain.Common;
using QuickBite.Domain.Orders;
using QuickBite.Domain.Restaurants;

namespace QuickBite.UnitTests.Domain;

public sealed class OrderPlacementTests
{
    [Theory]
    [InlineData("320.00", "40.00", "360.00")]
    [InlineData("499.99", "40.00", "539.99")]
    [InlineData("500.00", "0.00", "500.00")]
    public void Place_Subtotal_ProducesBriefTotals(string subtotal, string fee, string total)
    {
        decimal Parse(string s) => decimal.Parse(s, System.Globalization.CultureInfo.InvariantCulture);

        Order order = TestData.PlacedOrder(Parse(subtotal));

        Assert.Equal(Parse(subtotal), order.Subtotal);
        Assert.Equal(Parse(fee), order.DeliveryFee);
        Assert.Equal(Parse(total), order.Total);
    }

    [Fact]
    public void Place_ValidOrder_SnapshotsNamesPricesAndLineTotals()
    {
        Restaurant restaurant = TestData.OpenRestaurant();
        Dish dosa = TestData.Dish(1, restaurant.Id, 120m, "Masala Dosa");
        Dish coffee = TestData.Dish(2, restaurant.Id, 40m, "Filter Coffee");

        Order order = Order.Place(7, restaurant, [new OrderLine(1, 2), new OrderLine(2, 3)], [dosa, coffee],
            TestData.DefaultFee, TestData.Now);

        Assert.Equal(OrderStatus.Placed, order.Status);
        Assert.Equal(TestData.Now, order.PlacedAt);
        Assert.Equal(7, order.CustomerId);
        Assert.Collection(order.Items,
            i => { Assert.Equal("Masala Dosa", i.DishName); Assert.Equal(120m, i.UnitPrice); Assert.Equal(240m, i.LineTotal); },
            i => { Assert.Equal("Filter Coffee", i.DishName); Assert.Equal(40m, i.UnitPrice); Assert.Equal(120m, i.LineTotal); });
        Assert.Equal(360m, order.Subtotal);
        Assert.Equal(40m, order.DeliveryFee);
        Assert.Equal(400m, order.Total);
    }

    [Fact]
    public void Place_DishEditedAfterwards_OrderKeepsOriginalNameAndPrice()
    {
        Restaurant restaurant = TestData.OpenRestaurant();
        Dish dosa = TestData.Dish(1, restaurant.Id, 120m, "Masala Dosa");
        Order order = Order.Place(1, restaurant, [new OrderLine(1, 1)], [dosa], TestData.DefaultFee, TestData.Now);

        dosa.Update("Ghee Roast Dosa", null, 999m, DishCategory.MainCourse);

        OrderItem item = Assert.Single(order.Items);
        Assert.Equal("Masala Dosa", item.DishName);
        Assert.Equal(120m, item.UnitPrice);
        Assert.Equal(160m, order.Total);
    }

    [Fact]
    public void Place_RestaurantClosed_ThrowsBusinessRule()
    {
        Restaurant restaurant = TestData.OpenRestaurant();
        restaurant.Close();
        Dish dish = TestData.Dish(1, restaurant.Id, 100m);

        BusinessRuleException ex = Assert.Throws<BusinessRuleException>(() =>
            Order.Place(1, restaurant, [new OrderLine(1, 1)], [dish], TestData.DefaultFee, TestData.Now));

        Assert.Contains("closed", ex.Message);
    }

    [Fact]
    public void Place_UnavailableForeignAndMissingDishes_ListsEveryProblemDish()
    {
        Restaurant restaurant = TestData.OpenRestaurant(id: 1);
        Dish ok = TestData.Dish(1, restaurantId: 1, 100m, "Ok");
        Dish soldOut = TestData.Dish(2, restaurantId: 1, 100m, "Sold Out", available: false);
        Dish foreign = TestData.Dish(3, restaurantId: 2, 100m, "Other Place");

        BusinessRuleException ex = Assert.Throws<BusinessRuleException>(() =>
            Order.Place(1, restaurant,
                [new OrderLine(1, 1), new OrderLine(2, 1), new OrderLine(3, 1), new OrderLine(99, 1)],
                [ok, soldOut, foreign], TestData.DefaultFee, TestData.Now));

        Assert.Equal([2, 3, 99], ex.ProblemDishes.Select(p => p.DishId));
        Assert.Contains("unavailable", ex.ProblemDishes[0].Reason);
        Assert.Contains("not on this restaurant's menu", ex.ProblemDishes[1].Reason);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(11)]
    public void Place_QuantityOutOfRange_ThrowsValidation(int quantity)
    {
        Restaurant restaurant = TestData.OpenRestaurant();
        Dish dish = TestData.Dish(1, restaurant.Id, 100m);

        Assert.Throws<DomainValidationException>(() =>
            Order.Place(1, restaurant, [new OrderLine(1, quantity)], [dish], TestData.DefaultFee, TestData.Now));
    }

    [Fact]
    public void Place_NoLines_ThrowsValidation()
    {
        Assert.Throws<DomainValidationException>(() =>
            Order.Place(1, TestData.OpenRestaurant(), [], [], TestData.DefaultFee, TestData.Now));
    }

    [Fact]
    public void Place_TwentyOneDifferentDishes_ThrowsValidation()
    {
        Restaurant restaurant = TestData.OpenRestaurant();
        List<Dish> dishes = Enumerable.Range(1, 21).Select(i => TestData.Dish(i, restaurant.Id, 10m)).ToList();
        List<OrderLine> lines = dishes.Select(d => new OrderLine(d.Id, 1)).ToList();

        Assert.Throws<DomainValidationException>(() =>
            Order.Place(1, restaurant, lines, dishes, TestData.DefaultFee, TestData.Now));
    }

    [Fact]
    public void Place_SameDishTwice_ThrowsValidation()
    {
        Restaurant restaurant = TestData.OpenRestaurant();
        Dish dish = TestData.Dish(1, restaurant.Id, 100m);

        Assert.Throws<DomainValidationException>(() =>
            Order.Place(1, restaurant, [new OrderLine(1, 1), new OrderLine(1, 2)], [dish], TestData.DefaultFee, TestData.Now));
    }

    [Fact]
    public void Place_FractionalPrices_RoundsTotalsToPaise()
    {
        Restaurant restaurant = TestData.OpenRestaurant();
        Dish dish = TestData.Dish(1, restaurant.Id, 33.33m);

        Order order = Order.Place(1, restaurant, [new OrderLine(1, 3)], [dish], TestData.DefaultFee, TestData.Now);

        Assert.Equal(99.99m, order.Subtotal);
        Assert.Equal(139.99m, order.Total);
    }
}
