using QuickBite.Domain.Common;
using QuickBite.Domain.Customers;
using QuickBite.Domain.Restaurants;

namespace QuickBite.UnitTests.Domain;

public sealed class RestaurantTests
{
    [Fact]
    public void Create_ValidValues_StartsClosedWithJoinDate()
    {
        Restaurant restaurant = Restaurant.Create("  Spice Route ", "Bengaluru", TestData.Now);

        Assert.False(restaurant.IsOpen);
        Assert.Equal(TestData.Now, restaurant.JoinedAt);
        Assert.Equal("Spice Route", restaurant.Name);
    }

    [Theory]
    [InlineData("", "Pune")]
    [InlineData("Name", " ")]
    public void Create_MissingNameOrCity_Throws(string name, string city)
    {
        Assert.Throws<DomainValidationException>(() => Restaurant.Create(name, city, TestData.Now));
    }

    [Fact]
    public void Create_NameOver100Characters_Throws()
    {
        Assert.Throws<DomainValidationException>(() => Restaurant.Create(new string('a', 101), "Pune", TestData.Now));
    }
}

public sealed class DishTests
{
    [Fact]
    public void Create_ValidValues_IsAvailableByDefault()
    {
        Dish dish = Dish.Create(1, "Poha", "Flattened rice", 45.50m, DishCategory.Starter);

        Assert.True(dish.IsAvailable);
        Assert.Equal(45.50m, dish.Price);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-5")]
    [InlineData("10000.01")]
    [InlineData("12.345")]
    public void Create_InvalidPrice_Throws(string price)
    {
        decimal value = decimal.Parse(price, System.Globalization.CultureInfo.InvariantCulture);

        Assert.Throws<DomainValidationException>(() => Dish.Create(1, "Poha", null, value, DishCategory.Starter));
    }

    [Fact]
    public void Create_MaxPrice_IsAllowed()
    {
        Dish dish = Dish.Create(1, "Royal Thali", null, 10_000m, DishCategory.MainCourse);

        Assert.Equal(10_000m, dish.Price);
    }

    [Fact]
    public void Update_InvalidValues_ThrowsAndKeepsOldValues()
    {
        Dish dish = Dish.Create(1, "Poha", null, 45m, DishCategory.Starter);

        Assert.Throws<DomainValidationException>(() => dish.Update("Poha", null, 0m, DishCategory.Starter));
        Assert.Equal(45m, dish.Price);
    }

    [Fact]
    public void SetAvailability_Toggle_ChangesAvailability()
    {
        Dish dish = Dish.Create(1, "Poha", null, 45m, DishCategory.Starter);

        dish.SetAvailability(false);
        Assert.False(dish.IsAvailable);

        dish.SetAvailability(true);
        Assert.True(dish.IsAvailable);
    }
}

public sealed class CustomerTests
{
    [Fact]
    public void Register_MixedCaseEmail_StoresItLowerCasedAndTrimmed()
    {
        Customer customer = Customer.Register("Asha Verma", "  Asha.Verma@Example.COM ", "9876543210", TestData.Now);

        Assert.Equal("asha.verma@example.com", customer.Email);
        Assert.Equal(TestData.Now, customer.JoinedAt);
    }

    [Theory]
    [InlineData("12345")]
    [InlineData("98765432101")]
    [InlineData("98765abcde")]
    public void Register_PhoneNotTenDigits_Throws(string phone)
    {
        Assert.Throws<DomainValidationException>(() => Customer.Register("Asha", "asha@example.com", phone, TestData.Now));
    }

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("a@b")]
    public void Register_InvalidEmail_Throws(string email)
    {
        Assert.Throws<DomainValidationException>(() => Customer.Register("Asha", email, "9876543210", TestData.Now));
    }
}

public sealed class VegetarianDishTests // US-15
{
    [Fact]
    public void Create_WithoutVegetarianFlag_IsNotVegetarian()
    {
        Dish dish = Dish.Create(1, "Chicken Curry", null, 300m, DishCategory.MainCourse);

        Assert.False(dish.IsVegetarian);
    }

    [Fact]
    public void Create_And_Update_CanSetVegetarianFlag()
    {
        Dish dish = Dish.Create(1, "Paneer Tikka", null, 260m, DishCategory.Starter, isVegetarian: true);
        Assert.True(dish.IsVegetarian);

        dish.Update("Paneer Tikka", null, 260m, DishCategory.Starter, isVegetarian: false);
        Assert.False(dish.IsVegetarian);
    }
}
