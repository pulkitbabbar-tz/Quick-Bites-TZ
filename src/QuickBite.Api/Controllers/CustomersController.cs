using Microsoft.AspNetCore.Mvc;
using QuickBite.Application.Common;
using QuickBite.Application.Customers;
using QuickBite.Application.Orders;

namespace QuickBite.Api.Controllers;

/// <summary>Customers (US-09) and their order history (US-12).</summary>
[ApiController]
[Route("api/customers")]
[Produces("application/json")]
public sealed class CustomersController : ControllerBase
{
    /// <summary>US-09: sign up. The email must not already be registered, in any upper/lower case.</summary>
    [HttpPost]
    [ProducesResponseType<CustomerResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register(
        RegisterCustomerRequest request,
        [FromServices] RegisterCustomerHandler handler,
        CancellationToken cancellationToken)
    {
        CustomerResponse created = await handler.HandleAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>One customer (the Location target of US-09).</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType<CustomerResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CustomerResponse>> GetById(
        int id,
        [FromServices] ICustomerQueries queries,
        CancellationToken cancellationToken)
        => Ok(await queries.GetAsync(id, cancellationToken));

    /// <summary>US-12: the customer's orders, newest first, optionally filtered by status.</summary>
    [HttpGet("{id:int}/orders")]
    [ProducesResponseType<PagedResult<OrderSummary>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResult<OrderSummary>>> GetOrderHistory(
        int id,
        [FromQuery] OrderHistoryQuery query,
        [FromServices] IOrderQueries queries,
        CancellationToken cancellationToken)
        => Ok(await queries.GetHistoryAsync(id, query, cancellationToken));
}
