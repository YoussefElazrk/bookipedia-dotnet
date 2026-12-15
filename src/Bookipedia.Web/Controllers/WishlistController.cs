using System.Security.Claims;
using Bookipedia.Infrastructure.Data;
using Bookipedia.Domain.Entities;
using Bookipedia.Web.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Bookipedia.Web.Controllers;

[Authorize]
public class WishlistController : Controller
{
    private readonly BookipediaDbContext _db;

    public WishlistController(BookipediaDbContext db)
    {
        _db = db;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet("/wishlist")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var books = await _db.WishlistItems
            .AsNoTracking()
            .Where(w => w.UserId == UserId)
            .OrderByDescending(w => w.AddedAt)
            .Select(w => w.Book!)
            .ToListAsync(cancellationToken);

        return View(new WishlistViewModel { Books = books });
    }

    /// <summary>Adds or removes the book for the signed-in user, then sends them back where they were.</summary>
    [HttpPost("/wishlist/toggle/{bookId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle(int bookId, string? returnUrl, CancellationToken cancellationToken)
    {
        var bookExists = await _db.Books.AnyAsync(b => b.Id == bookId, cancellationToken);
        if (!bookExists)
        {
            return NotFound();
        }

        var existing = await _db.WishlistItems
            .FirstOrDefaultAsync(w => w.UserId == UserId && w.BookId == bookId, cancellationToken);

        if (existing is null)
        {
            _db.WishlistItems.Add(new WishlistItem { UserId = UserId, BookId = bookId });
            TempData["WishlistMessage"] = "Added to your wishlist.";
        }
        else
        {
            _db.WishlistItems.Remove(existing);
            TempData["WishlistMessage"] = "Removed from your wishlist.";
        }

        await _db.SaveChangesAsync(cancellationToken);

        return LocalRedirect(returnUrl ?? Url.Action(nameof(Index))!);
    }

    [HttpPost("/wishlist/remove/{bookId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int bookId, CancellationToken cancellationToken)
    {
        var existing = await _db.WishlistItems
            .FirstOrDefaultAsync(w => w.UserId == UserId && w.BookId == bookId, cancellationToken);

        if (existing is not null)
        {
            _db.WishlistItems.Remove(existing);
            await _db.SaveChangesAsync(cancellationToken);
        }

        TempData["WishlistMessage"] = "Removed from your wishlist.";
        return RedirectToAction(nameof(Index));
    }
}
