using QuickBite.Application.Common;
using QuickBite.Domain.Common;
using QuickBite.Domain.Restaurants;

namespace QuickBite.Application.Menu;

/// <summary>US-05: add a dish to a restaurant's menu.</summary>
public sealed class AddDishHandler(IRestaurantRepository restaurants, IDishRepository dishes, IUnitOfWork unitOfWork)
{
    public async Task<DishResponse> HandleAsync(int restaurantId, DishDetailsRequest request, CancellationToken cancellationToken)
    {
        if (!await restaurants.ExistsAsync(restaurantId, cancellationToken))
        {
            throw new NotFoundException("Restaurant", restaurantId); // US-05 AC4
        }

        Dish dish = Dish.Create(restaurantId, request.Name, request.Description, request.Price!.Value, request.Category!.Value,
            request.IsVegetarian);
        dishes.Add(dish);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return dish.ToResponse();
    }
}

/// <summary>US-06: edit a dish. Past orders keep their own snapshot, so they do not change (AC2).</summary>
public sealed class UpdateDishHandler(IDishRepository dishes, IUnitOfWork unitOfWork)
{
    public async Task HandleAsync(int restaurantId, int dishId, DishDetailsRequest request, CancellationToken cancellationToken)
    {
        Dish dish = await dishes.GetAsync(restaurantId, dishId, cancellationToken)
            ?? throw new NotFoundException("Dish", dishId);

        dish.Update(request.Name, request.Description, request.Price!.Value, request.Category!.Value, request.IsVegetarian);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}

/// <summary>US-07: take a dish off sale or put it back. Dishes are never deleted (AC2).</summary>
public sealed class SetDishAvailabilityHandler(IDishRepository dishes, IUnitOfWork unitOfWork)
{
    public async Task HandleAsync(int restaurantId, int dishId, SetDishAvailabilityRequest request, CancellationToken cancellationToken)
    {
        Dish dish = await dishes.GetAsync(restaurantId, dishId, cancellationToken)
            ?? throw new NotFoundException("Dish", dishId);

        dish.SetAvailability(request.IsAvailable!.Value);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}

internal static class DishMapping
{
    public static DishResponse ToResponse(this Dish dish) =>
        new(dish.Id, dish.RestaurantId, dish.Name, dish.Description, dish.Price, dish.Category, dish.IsAvailable, dish.IsVegetarian);
}
