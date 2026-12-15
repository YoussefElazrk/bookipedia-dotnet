using System.Security.Claims;
using Bookipedia.Domain;
using Bookipedia.Domain.Carting;
using Bookipedia.Domain.Ordering;
using Bookipedia.Infrastructure.Identity;
using Bookipedia.Web.Models.Dtos;
using Bookipedia.Web.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Bookipedia.Web.Controllers;

[Authorize]
public class CartController : Controller
{
    private readonly ICartService _cart;
    private readonly IOrderService _orders;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly StoreSettings _store;

    public CartController(ICartService cart, IOrderService orders, UserManager<ApplicationUser> userManager, StoreSettings store)
    {
        _cart = cart;
        _orders = orders;
        _userManager = userManager;
        _store = store;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet("/cart")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var lines = await _cart.GetLinesAsync(UserId, cancellationToken);

        return View(new CartViewModel
        {
            Lines = lines,
            Totals = _cart.CalculateTotals(lines)
        });
    }

    [HttpPost("/cart/add")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int bookId, int quantity = 1, CancellationToken cancellationToken = default)
    {
        var result = await _cart.AddAsync(UserId, bookId, quantity, cancellationToken);
        return Json(await BuildSummaryAsync(result, cancellationToken));
    }

    [HttpPost("/cart/set-quantity")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetQuantity(int bookId, int quantity, CancellationToken cancellationToken = default)
    {
        var result = await _cart.SetQuantityAsync(UserId, bookId, quantity, cancellationToken);
        var totals = await _cart.GetTotalsAsync(UserId, cancellationToken);
        var line = (await _cart.GetLinesAsync(UserId, cancellationToken)).FirstOrDefault(l => l.BookId == bookId);

        return Json(new CartLineUpdateDto(
            Success: result.Success,
            Message: result.Error,
            CartCount: totals.ItemCount,
            Subtotal: _store.FormatPrice(totals.Subtotal),
            Shipping: _store.FormatPrice(totals.Shipping),
            Total: _store.FormatPrice(totals.Total),
            Quantity: line?.Quantity ?? 0,
            LineTotal: _store.FormatPrice(line?.LineTotal ?? 0m)));
    }

    [HttpPost("/cart/remove/{bookId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int bookId, CancellationToken cancellationToken)
    {
        await _cart.RemoveAsync(UserId, bookId, cancellationToken);
        TempData["CartMessage"] = "Item removed from your cart.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("/cart/checkout")]
    public async Task<IActionResult> Checkout(CancellationToken cancellationToken)
    {
        var lines = await _cart.GetLinesAsync(UserId, cancellationToken);
        if (lines.Count == 0)
        {
            TempData["CartMessage"] = "Your cart is empty, so there is nothing to check out.";
            return RedirectToAction(nameof(Index));
        }

        var model = new CheckoutViewModel
        {
            Lines = lines,
            Totals = _cart.CalculateTotals(lines)
        };

        await PrefillFromProfileAsync(model);
        return View(model);
    }

    [HttpPost("/cart/checkout")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Checkout(CheckoutViewModel model, CancellationToken cancellationToken)
    {
        var lines = await _cart.GetLinesAsync(UserId, cancellationToken);
        if (lines.Count == 0)
        {
            TempData["CartMessage"] = "Your cart is empty, so there is nothing to check out.";
            return RedirectToAction(nameof(Index));
        }

        if (!ModelState.IsValid)
        {
            model.Lines = lines;
            model.Totals = _cart.CalculateTotals(lines);
            return View(model);
        }

        var result = await _orders.PlaceOrderAsync(
            UserId,
            new CheckoutInput(model.Name, model.Phone, model.Address, model.City, model.PostalCode),
            cancellationToken);

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "The order could not be placed.");
            model.Lines = lines;
            model.Totals = _cart.CalculateTotals(lines);
            return View(model);
        }

        return RedirectToAction("Details", "Orders", new { id = result.OrderId, placed = true });
    }

    private async Task<CartSummaryDto> BuildSummaryAsync(CartOperationResult result, CancellationToken cancellationToken)
    {
        var totals = await _cart.GetTotalsAsync(UserId, cancellationToken);

        return new CartSummaryDto(
            Success: result.Success,
            Message: result.Error,
            CartCount: totals.ItemCount,
            Subtotal: _store.FormatPrice(totals.Subtotal),
            Shipping: _store.FormatPrice(totals.Shipping),
            Total: _store.FormatPrice(totals.Total),
            HasFreeShipping: totals.HasFreeShipping,
            AmountUntilFreeShipping: _store.FormatPrice(totals.AmountUntilFreeShipping));
    }

    private async Task PrefillFromProfileAsync(CheckoutViewModel model)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
        {
            return;
        }

        model.Name = string.IsNullOrWhiteSpace(user.FullName) ? string.Empty : user.FullName;
        model.Phone = user.PhoneNumber ?? string.Empty;
        model.Address = user.Address ?? string.Empty;
        model.City = user.City ?? string.Empty;
        model.PostalCode = user.PostalCode;
    }
}
