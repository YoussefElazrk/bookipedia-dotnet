using Bookipedia.Web.Data;
using Bookipedia.Web.Models.Entities;
using Bookipedia.Web.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Bookipedia.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class OrdersController : Controller
{
    private readonly BookipediaDbContext _db;

    public OrdersController(BookipediaDbContext db)
    {
        _db = db;
    }

    [HttpGet("/admin/orders")]
    public async Task<IActionResult> Index(OrderStatus? status, CancellationToken cancellationToken)
    {
        var query = _db.Orders.AsNoTracking().Include(o => o.Items).AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(o => o.Status == status.Value);
        }

        var orders = await query
            .OrderByDescending(o => o.PlacedAt)
            .Take(200)
            .ToListAsync(cancellationToken);

        ViewData["Status"] = status;
        return View(new AdminOrdersViewModel { Orders = orders });
    }

    [HttpGet("/admin/orders/{id:int}")]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var order = await _db.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .ThenInclude(i => i.Book)
            .Include(o => o.User)
            .FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

        if (order is null)
        {
            return NotFound();
        }

        return View(order);
    }

    [HttpPost("/admin/orders/{id:int}/status")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, OrderStatus status, CancellationToken cancellationToken)
    {
        var order = await _db.Orders.FirstOrDefaultAsync(o => o.Id == id, cancellationToken);
        if (order is null)
        {
            return NotFound();
        }

        order.Status = status;
        await _db.SaveChangesAsync(cancellationToken);

        TempData["AdminMessage"] = $"Order {order.OrderNumber} marked as {status}.";
        return RedirectToAction(nameof(Details), new { id });
    }
}
