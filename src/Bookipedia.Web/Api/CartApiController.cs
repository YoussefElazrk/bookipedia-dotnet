using Bookipedia.Domain.Carting;
using Bookipedia.Web.Auth;
using Bookipedia.Web.Models.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bookipedia.Web.Api;

/// <summary>
/// The cart over JSON. Same <see cref="ICartService"/> the MVC pages use, so stock clamping
/// and totals are identical no matter which surface called.
/// </summary>
[ApiController]
[Route("api/v1/cart")]
[Tags("Cart")]
[Authorize(AuthenticationSchemes = AuthSchemes.CookieOrBearer)]
public class CartApiController : ApiControllerBase
{
    private readonly ICartService _cart;

    public CartApiController(ICartService cart)
    {
        _cart = cart;
    }

    /// <summary>The signed-in user's cart with totals.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(CartDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<CartDto>> Get(CancellationToken cancellationToken)
    {
        var lines = await _cart.GetLinesAsync(CurrentUserId, cancellationToken);
        return Ok(CartDto.From(lines, _cart.CalculateTotals(lines)));
    }

    /// <summary>Adds a book to the cart, or increases its quantity.</summary>
    [HttpPost("items")]
    [ProducesResponseType(typeof(CartDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<CartDto>> AddItem(AddCartItemRequest request, CancellationToken cancellationToken)
    {
        var result = await _cart.AddAsync(CurrentUserId, request.BookId, request.Quantity, cancellationToken);
        if (!result.Success)
        {
            return ApiProblem(StatusCodes.Status400BadRequest, "Could not add that book", result.Error);
        }

        return Ok(await BuildCartAsync(cancellationToken));
    }

    /// <summary>Sets the quantity of a line. 0 removes the line.</summary>
    [HttpPut("items/{bookId:int}")]
    [ProducesResponseType(typeof(CartDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<CartDto>> UpdateItem(int bookId, UpdateCartItemRequest request, CancellationToken cancellationToken)
    {
        if (request.Quantity <= 0)
        {
            await _cart.RemoveAsync(CurrentUserId, bookId, cancellationToken);
            return Ok(await BuildCartAsync(cancellationToken));
        }

        var result = await _cart.SetQuantityAsync(CurrentUserId, bookId, request.Quantity, cancellationToken);
        if (!result.Success)
        {
            return ApiProblem(StatusCodes.Status400BadRequest, "Could not update that line", result.Error);
        }

        return Ok(await BuildCartAsync(cancellationToken));
    }

    /// <summary>Removes a line from the cart.</summary>
    [HttpDelete("items/{bookId:int}")]
    [ProducesResponseType(typeof(CartDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<CartDto>> RemoveItem(int bookId, CancellationToken cancellationToken)
    {
        await _cart.RemoveAsync(CurrentUserId, bookId, cancellationToken);
        return Ok(await BuildCartAsync(cancellationToken));
    }

    private async Task<CartDto> BuildCartAsync(CancellationToken cancellationToken)
    {
        var lines = await _cart.GetLinesAsync(CurrentUserId, cancellationToken);
        return CartDto.From(lines, _cart.CalculateTotals(lines));
    }
}
