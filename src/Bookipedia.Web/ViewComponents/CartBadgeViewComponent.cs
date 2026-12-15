using System.Security.Claims;
using Bookipedia.Domain.Carting;
using Microsoft.AspNetCore.Mvc;

namespace Bookipedia.Web.ViewComponents;

/// <summary>
/// Renders the cart count in the header. The PHP version ran a SUM(quantity) query
/// in header.php on every page load, including pages with no badge.
/// </summary>
public class CartBadgeViewComponent : ViewComponent
{
    private readonly ICartService _cart;

    public CartBadgeViewComponent(ICartService cart)
    {
        _cart = cart;
    }

    public async Task<IViewComponentResult> InvokeAsync(CancellationToken cancellationToken)
    {
        var principal = UserClaimsPrincipal;
        if (principal.Identity?.IsAuthenticated != true)
        {
            return View(0);
        }

        var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null)
        {
            return View(0);
        }

        return View(await _cart.GetItemCountAsync(userId, cancellationToken));
    }
}
