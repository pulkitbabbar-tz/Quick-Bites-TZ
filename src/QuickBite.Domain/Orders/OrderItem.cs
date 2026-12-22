using QuickBite.Domain.Common;

namespace QuickBite.Domain.Orders;

/// <summary>
/// One line of an order. It keeps a SNAPSHOT of the dish name and price at the moment of ordering
/// (US-10 AC7). If the restaurant later renames the dish or changes its price, this line does not change,
/// because an order is a financial record. DishId is kept only as a reference back to the menu.
/// </summary>
public sealed class OrderItem : Entity
{
    private OrderItem()
    {
        // For EF Core only.
        DishName = null!;
    }

    internal OrderItem(int dishId, string dishName, decimal unitPrice, int quantity)
    {
        DishId = dishId;
        DishName = dishName;
        UnitPrice = unitPrice;
        Quantity = quantity;
        LineTotal = Money.Round(unitPrice * quantity);
    }

    public int OrderId { get; private set; }
    public int DishId { get; private set; }
    public string DishName { get; private set; }
    public decimal UnitPrice { get; private set; }
    public int Quantity { get; private set; }
    public decimal LineTotal { get; private set; }
}
