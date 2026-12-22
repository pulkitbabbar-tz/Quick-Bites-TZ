namespace QuickBite.Domain.Orders;

/// <summary>What the customer asked for: which dish, how many.</summary>
public sealed record OrderLine(int DishId, int Quantity);
