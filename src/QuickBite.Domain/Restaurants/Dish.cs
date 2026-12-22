using QuickBite.Domain.Common;

namespace QuickBite.Domain.Restaurants;

/// <summary>
/// A dish on one restaurant's menu. A dish belongs to exactly one restaurant and is never deleted
/// (US-07 AC2), so past orders that include it stay intact. It can only be taken off sale.
/// </summary>
public sealed class Dish : Entity
{
    public const int NameMaxLength = 100;
    public const int DescriptionMaxLength = 500;
    public const double MinPriceExclusive = 0;
    public const double MaxPrice = 10_000;

    private Dish()
    {
        // For EF Core only.
        Name = null!;
    }

    private Dish(int restaurantId) : this()
    {
        RestaurantId = restaurantId;
        IsAvailable = true; // US-05 AC3: a new dish is available by default.
    }

    public int RestaurantId { get; private set; }
    public string Name { get; private set; }
    public string? Description { get; private set; }
    public decimal Price { get; private set; }
    public DishCategory Category { get; private set; }
    public bool IsAvailable { get; private set; }

    /// <summary>US-15 (Sprint 2). Dishes that existed before Sprint 2 are treated as not vegetarian.</summary>
    public bool IsVegetarian { get; private set; }

    /// <summary>US-05: add a dish to a restaurant's menu.</summary>
    public static Dish Create(int restaurantId, string name, string? description, decimal price, DishCategory category,
        bool isVegetarian = false)
    {
        Dish dish = new(restaurantId);
        dish.ApplyDetails(name, description, price, category, isVegetarian); // validates everything before the dish is returned
        return dish;
    }

    /// <summary>
    /// US-06: edit a dish. The same rules as US-05 apply (AC1).
    /// Orders already placed keep their own copy of name and price, so they are unaffected (AC2).
    /// </summary>
    public void Update(string name, string? description, decimal price, DishCategory category, bool isVegetarian = false)
        => ApplyDetails(name, description, price, category, isVegetarian);

    /// <summary>US-07: take a dish off sale (false) or put it back on sale (true).</summary>
    public void SetAvailability(bool isAvailable) => IsAvailable = isAvailable;

    private void ApplyDetails(string name, string? description, decimal price, DishCategory category, bool isVegetarian)
    {
        if (price <= (decimal)MinPriceExclusive || price > (decimal)MaxPrice)
        {
            throw new DomainValidationException("Dish price must be greater than 0 and at most 10,000.");
        }

        if (!Money.HasAtMostTwoDecimals(price))
        {
            throw new DomainValidationException("Dish price can have at most 2 decimal places.");
        }

        if (!Enum.IsDefined(category))
        {
            throw new DomainValidationException("Dish category must be Starter, MainCourse, Dessert or Beverage.");
        }

        Name = Guard.RequiredText(name, "Dish name", NameMaxLength);
        Description = Guard.OptionalText(description, "Dish description", DescriptionMaxLength);
        Price = price;
        Category = category;
        IsVegetarian = isVegetarian;
    }
}
