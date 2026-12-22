using QuickBite.Application.Common;
using QuickBite.Domain.Common;
using QuickBite.Domain.Restaurants;

namespace QuickBite.Application.Restaurants;

/// <summary>US-01: onboard a restaurant.</summary>
public sealed class CreateRestaurantHandler(IRestaurantRepository restaurants, IUnitOfWork unitOfWork, TimeProvider clock)
{
    public async Task<RestaurantResponse> HandleAsync(CreateRestaurantRequest request, CancellationToken cancellationToken)
    {
        Restaurant restaurant = Restaurant.Create(request.Name, request.City, clock.GetUtcNow()); // starts closed
        restaurants.Add(restaurant);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new RestaurantResponse(restaurant.Id, restaurant.Name, restaurant.City, restaurant.IsOpen, restaurant.JoinedAt,
            AvailableDishCount: 0); // brand new: no dishes yet
    }
}

/// <summary>US-04: open or close a restaurant. Existing orders are not touched (AC3).</summary>
public sealed class SetRestaurantStatusHandler(IRestaurantRepository restaurants, IUnitOfWork unitOfWork)
{
    public async Task HandleAsync(int restaurantId, SetRestaurantStatusRequest request, CancellationToken cancellationToken)
    {
        Restaurant restaurant = await restaurants.GetByIdAsync(restaurantId, cancellationToken)
            ?? throw new NotFoundException("Restaurant", restaurantId);

        if (request.IsOpen!.Value) // validated as required before we get here
        {
            restaurant.Open();
        }
        else
        {
            restaurant.Close();
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
