using System.Security.Claims;
using Bookipedia.Web.Data;
using Bookipedia.Web.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Bookipedia.Web.Controllers;

public class BooksController : Controller
{
    private const int PageSize = 10;

    private readonly BookipediaDbContext _db;

    public BooksController(BookipediaDbContext db)
    {
        _db = db;
    }

    [HttpGet("/books")]
    public async Task<IActionResult> Index(string? search, int page = 1, CancellationToken cancellationToken = default)
    {
        var query = _db.Books.AsNoTracking().Include(b => b.Category).AsQueryable();

        var term = search?.Trim();
        if (!string.IsNullOrEmpty(term))
        {
            var pattern = term.ToLower();
            query = query.Where(b => b.Title.ToLower().Contains(pattern) || b.Author.ToLower().Contains(pattern));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)PageSize));

        // The PHP version trusted ?page and produced OFFSET -10 for page 0. Clamp instead.
        var currentPage = Math.Clamp(page, 1, totalPages);

        var books = await query
            .OrderBy(b => b.Id)
            .Skip((currentPage - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync(cancellationToken);

        return View(new CatalogViewModel
        {
            Books = books,
            Search = term,
            Page = currentPage,
            PageSize = PageSize,
            TotalCount = totalCount,
            TotalPages = totalPages
        });
    }

    [HttpGet("/best-sellers")]
    public async Task<IActionResult> BestSellers(CancellationToken cancellationToken)
    {
        var books = await _db.Books
            .AsNoTracking()
            .Include(b => b.Category)
            .Where(b => b.IsBestseller)
            .OrderBy(b => b.Id)
            .ToListAsync(cancellationToken);

        return View(new BestSellersViewModel { Books = books });
    }

    [HttpGet("/books/{id:int}")]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var book = await _db.Books
            .AsNoTracking()
            .Include(b => b.Category)
            .FirstOrDefaultAsync(b => b.Id == id, cancellationToken);

        if (book is null)
        {
            return NotFound();
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var inWishlist = userId is not null && await _db.WishlistItems
            .AnyAsync(w => w.UserId == userId && w.BookId == id, cancellationToken);

        return View(new BookDetailsViewModel(book, inWishlist));
    }
}
