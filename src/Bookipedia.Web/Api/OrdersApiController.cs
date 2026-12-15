using Bookipedia.Domain.Ordering;
using Bookipedia.Web.Auth;
using Bookipedia.Web.Models.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bookipedia.Web.Api;

[ApiController]
[Route("api/v1/orders")]
[Tags("Orders")]
[Authorize(AuthenticationSchemes = AuthSchemes.CookieOrBearer)]
public class OrdersApiController : ApiControllerBase
{
    private readonly IOrderService _orders;

    public OrdersApiController(IOrderService orders)
    {
        _orders = orders;
    }

    /// <summary>The signed-in user's order history, newest first.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<OrderDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<OrderDto>>> List(CancellationToken cancellationToken)
    {
        var orders = await _orders.GetOrdersAsync(CurrentUserId, cancellationToken);
        return Ok(orders.Select(OrderDto.From).ToList());
    }

    /// <summary>One order and its lines. Another user's order answers 404, not 403.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(OrderDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderDto>> Get(int id, CancellationToken cancellationToken)
    {
        var order = await _orders.GetOrderAsync(CurrentUserId, id, cancellationToken);
        if (order is null)
        {
            return ApiProblem(StatusCodes.Status404NotFound, "Order not found", $"No order {id} for this account.");
        }

        return Ok(OrderDto.From(order));
    }

    /// <summary>
    /// Turns the cart into an order: header, price snapshots, stock decrement and an empty
    /// cart, all in one transaction. Returns 201 with the new order's location.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(OrderDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<OrderDto>> Create(CreateOrderRequest request, CancellationToken cancellationToken)
    {
        var result = await _orders.PlaceOrderAsync(
            CurrentUserId,
            new CheckoutInput(request.Name, request.Phone, request.Address, request.City, request.PostalCode),
            cancellationToken);

        if (!result.Success || result.OrderId is null)
        {
            return ApiProblem(StatusCodes.Status400BadRequest, "Could not place the order", result.Error);
        }

        var order = await _orders.GetOrderAsync(CurrentUserId, result.OrderId.Value, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = result.OrderId.Value }, order is null ? null : OrderDto.From(order));
    }
}
