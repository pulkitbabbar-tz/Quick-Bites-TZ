using Microsoft.AspNetCore.Mvc;
using QuickBite.Application.Orders;

namespace QuickBite.Api.Controllers;

/// <summary>Orders: place (US-10), view (US-11), move forward (US-13), cancel (US-14).</summary>
[ApiController]
[Route("api/orders")]
public sealed class OrdersController : ControllerBase
{
    /// <summary>US-10: place an order with one restaurant.</summary>
    /// <response code="400">Request itself is wrong: no dishes or more than 20, quantity outside 1-10, same dish twice.</response>
    /// <response code="404">Customer or restaurant does not exist.</response>
    /// <response code="422">Restaurant is closed, or some dishes are unavailable / not on its menu (listed in problemDishes).</response>
    [HttpPost]
    [ProducesResponseType<OrderResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Place(
        PlaceOrderRequest request,
        [FromServices] PlaceOrderHandler handler,
        CancellationToken cancellationToken)
    {
        OrderResponse created = await handler.HandleAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>US-11: full order details, fetched in a single database query.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType<OrderResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderResponse>> GetById(
        int id,
        [FromServices] IOrderQueries queries,
        CancellationToken cancellationToken)
        => Ok(await queries.GetAsync(id, cancellationToken));

    /// <summary>US-13: move the order to its next status (Placed -> Preparing -> OutForDelivery -> Delivered).</summary>
    /// <response code="409">The requested status skips a step, goes backwards, or the order is already final.</response>
    [HttpPatch("{id:int}/status")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ChangeStatus(
        int id,
        ChangeOrderStatusRequest request,
        [FromServices] ChangeOrderStatusHandler handler,
        CancellationToken cancellationToken)
    {
        await handler.HandleAsync(id, request, cancellationToken);
        return NoContent();
    }

    /// <summary>US-14: cancel the order. Only possible while it is still Placed. US-16: a reason is required.</summary>
    /// <response code="400">The reason is missing or longer than 250 characters.</response>
    /// <response code="409">The order is no longer Placed.</response>
    [HttpPost("{id:int}/cancel")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Cancel(
        int id,
        CancelOrderRequest request,
        [FromServices] CancelOrderHandler handler,
        CancellationToken cancellationToken)
    {
        await handler.HandleAsync(id, request, cancellationToken);
        return NoContent();
    }
}
