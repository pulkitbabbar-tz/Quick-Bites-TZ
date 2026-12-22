using Microsoft.AspNetCore.Mvc;
using QuickBite.Application.Common;
using QuickBite.Application.Menu;

namespace QuickBite.Api.Controllers;

/// <summary>A restaurant's menu (US-05 to US-08). Dishes live under their restaurant in the URL.</summary>
[ApiController]
[Route("api/restaurants/{restaurantId:int}/dishes")]
[Produces("application/json")]
public sealed class DishesController : ControllerBase
{
    /// <summary>US-05: add a dish. It is available by default.</summary>
    [HttpPost]
    [ProducesResponseType<DishResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Add(
        int restaurantId,
        DishDetailsRequest request,
        [FromServices] AddDishHandler handler,
        CancellationToken cancellationToken)
    {
        DishResponse created = await handler.HandleAsync(restaurantId, request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { restaurantId, dishId = created.Id }, created);
    }

    /// <summary>US-08: browse the menu with filters, sorting and paging.</summary>
    [HttpGet]
    [ProducesResponseType<PagedResult<DishResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResult<DishResponse>>> List(
        int restaurantId,
        [FromQuery] MenuQuery query,
        [FromServices] IMenuQueries queries,
        CancellationToken cancellationToken)
        => Ok(await queries.ListAsync(restaurantId, query, cancellationToken));

    /// <summary>One dish (also the Location target of US-05).</summary>
    [HttpGet("{dishId:int}")]
    [ProducesResponseType<DishResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DishResponse>> GetById(
        int restaurantId,
        int dishId,
        [FromServices] IMenuQueries queries,
        CancellationToken cancellationToken)
        => Ok(await queries.GetDishAsync(restaurantId, dishId, cancellationToken));

    /// <summary>US-06: edit name, description, price or category.</summary>
    [HttpPut("{dishId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        int restaurantId,
        int dishId,
        DishDetailsRequest request,
        [FromServices] UpdateDishHandler handler,
        CancellationToken cancellationToken)
    {
        await handler.HandleAsync(restaurantId, dishId, request, cancellationToken);
        return NoContent();
    }

    /// <summary>US-07: take the dish off sale (false) or back on sale (true).</summary>
    [HttpPatch("{dishId:int}/availability")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetAvailability(
        int restaurantId,
        int dishId,
        SetDishAvailabilityRequest request,
        [FromServices] SetDishAvailabilityHandler handler,
        CancellationToken cancellationToken)
    {
        await handler.HandleAsync(restaurantId, dishId, request, cancellationToken);
        return NoContent();
    }
}
