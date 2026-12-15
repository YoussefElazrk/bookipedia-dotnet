using System.Security.Claims;
using Bookipedia.Domain.Catalog;
using Bookipedia.Infrastructure.Data;
using Bookipedia.Web.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Bookipedia.Web.Controllers;

public class BooksController : Controller
{
    private const int PageSize = 10;

    private readonly ICatalogService _catalog;
    private readonly BookipediaDbContext _db;

    public BooksController(ICatalogService catalog, BookipediaDbContext db)
    {
        _catalog = catalog;
        _db = db;
    }

    [HttpGet("/books")]
    public async Task<IActionResult> Index(string? search, string? category, int page = 1, CancellationToken cancellationToken = default)
    {
        var result = await _catalog.SearchAsync(new CatalogQuery(search, category, page, PageSize), cancellationToken);

        return View(new CatalogViewModel
        {
            Books = result.Items,
            Categories = await _catalog.GetCategoriesAsync(cancellationToken),
            Search = search?.Trim(),
            Category = category,
            Page = result.Page,
            PageSize = result.PageSize,
            TotalCount = result.TotalCount,
            TotalPages = result.TotalPages
        });
    }

    [HttpGet("/best-sellers")]
    public async Task<IActionResult> BestSellers(CancellationToken cancellationToken)
    {
        var books = await _catalog.GetBestSellersAsync(cancellationToken);
        return View(new BestSellersViewModel { Books = books });
    }

    [HttpGet("/books/{id:int}")]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var book = await _catalog.GetByIdAsync(id, cancellationToken);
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
