using System.Security.Claims;
using Bookipedia.Domain.Ordering;
using Bookipedia.Web.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bookipedia.Web.Controllers;

[Authorize]
public class OrdersController : Controller
{
    private readonly IOrderService _orders;

    public OrdersController(IOrderService orders)
    {
        _orders = orders;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet("/orders")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var orders = await _orders.GetOrdersAsync(UserId, cancellationToken);
        return View(new OrdersListViewModel { Orders = orders });
    }

    [HttpGet("/orders/{id:int}")]
    public async Task<IActionResult> Details(int id, bool placed, CancellationToken cancellationToken)
    {
        var order = await _orders.GetOrderAsync(UserId, id, cancellationToken);
        if (order is null)
        {
            return NotFound();
        }

        ViewData["JustPlaced"] = placed;
        return View(order);
    }
}
