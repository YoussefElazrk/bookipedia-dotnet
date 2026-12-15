using System.Security.Claims;
using Bookipedia.Web.Data;
using Bookipedia.Web.Models.Entities;
using Bookipedia.Web.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Bookipedia.Web.Controllers;

[Authorize]
public class OrdersController : Controller
{
    private readonly BookipediaDbContext _db;

    public OrdersController(BookipediaDbContext db)
    {
        _db = db;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet("/orders")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var orders = await _db.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .Where(o => o.UserId == UserId)
            .OrderByDescending(o => o.PlacedAt)
            .ToListAsync(cancellationToken);

        return View(new OrdersListViewModel { Orders = orders });
    }

    [HttpGet("/orders/{id:int}")]
    public async Task<IActionResult> Details(int id, bool placed, CancellationToken cancellationToken)
    {
        var order = await _db.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .ThenInclude(i => i.Book)
            .FirstOrDefaultAsync(o => o.Id == id && o.UserId == UserId, cancellationToken);

        if (order is null)
        {
            return NotFound();
        }

        ViewData["JustPlaced"] = placed;
        return View(order);
    }
}
