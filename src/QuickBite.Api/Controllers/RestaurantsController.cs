using Microsoft.AspNetCore.Mvc;
using QuickBite.Application.Common;
using QuickBite.Application.Restaurants;

namespace QuickBite.Api.Controllers;

/// <summary>
/// Restaurants (US-01 to US-04). Controllers stay thin: bind + validate the request (automatic with
/// [ApiController]), call one handler or query, return the right status code. No business rules, no try/catch.
/// </summary>
[ApiController]
[Route("api/restaurants")]
[Produces("application/json")]
public sealed class RestaurantsController : ControllerBase
{
    /// <summary>US-01: onboard a restaurant. It starts closed.</summary>
    [HttpPost]
    [ProducesResponseType<RestaurantResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create(
        CreateRestaurantRequest request,
        [FromServices] CreateRestaurantHandler handler,
        CancellationToken cancellationToken)
    {
        RestaurantResponse created = await handler.HandleAsync(request, cancellationToken);
        // 201 + Location header pointing at GET /api/restaurants/{id} (US-01 AC3)
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>US-02: browse restaurants with optional city / open filters, sorting and paging.</summary>
    [HttpGet]
    [ProducesResponseType<PagedResult<RestaurantSummary>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<RestaurantSummary>>> List(
        [FromQuery] RestaurantListQuery query,
        [FromServices] IRestaurantQueries queries,
        CancellationToken cancellationToken)
        => Ok(await queries.ListAsync(query, cancellationToken));

    /// <summary>US-03: restaurant details, including how many dishes are available right now.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType<RestaurantResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RestaurantResponse>> GetById(
        int id,
        [FromServices] IRestaurantQueries queries,
        CancellationToken cancellationToken)
        => Ok(await queries.GetAsync(id, cancellationToken));

    /// <summary>US-04: open or close the restaurant.</summary>
    [HttpPatch("{id:int}/status")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> SetStatus(
        int id,
        SetRestaurantStatusRequest request,
        [FromServices] SetRestaurantStatusHandler handler,
        CancellationToken cancellationToken)
    {
        await handler.HandleAsync(id, request, cancellationToken);
        return NoContent();
    }
}
