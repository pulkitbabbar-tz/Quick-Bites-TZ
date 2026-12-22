using QuickBite.Domain.Common;

namespace QuickBite.Domain.Restaurants;

/// <summary>
/// A restaurant listed on QuickBite. It is either open or closed for new orders at any moment.
/// Properties have private setters: the only way to change a restaurant is through its methods,
/// so the rules below can never be bypassed.
/// </summary>
public sealed class Restaurant : Entity
{
    public const int NameMaxLength = 100;
    public const int CityMaxLength = 100;

    private Restaurant()
    {
        // For EF Core only (it builds objects from database rows).
        Name = null!;
        City = null!;
    }

    private Restaurant(string name, string city, DateTimeOffset joinedAt)
    {
        Name = name;
        City = city;
        JoinedAt = joinedAt;
        IsOpen = false; // US-01 AC2: a new restaurant starts closed.
    }

    public string Name { get; private set; }
    public string City { get; private set; }
    public bool IsOpen { get; private set; }
    public DateTimeOffset JoinedAt { get; private set; }

    /// <summary>US-01: onboard a restaurant. Name required (max 100), city required.</summary>
    public static Restaurant Create(string name, string city, DateTimeOffset now)
    {
        return new Restaurant(
            Guard.RequiredText(name, "Restaurant name", NameMaxLength),
            Guard.RequiredText(city, "City", CityMaxLength),
            now);
    }

    /// <summary>US-04: open for orders.</summary>
    public void Open() => IsOpen = true;

    /// <summary>US-04: close for orders. Orders already placed are not touched (AC3).</summary>
    public void Close() => IsOpen = false;
}
