using Bookipedia.Domain.Catalog;
using Bookipedia.Domain.Entities;
using Bookipedia.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Bookipedia.Infrastructure.Services;

/// <summary>
/// Read-side queries for the catalogue. One implementation, used by both the MVC
/// controllers and the REST API, so a search or a page clamp behaves the same everywhere.
/// </summary>
public class CatalogService : ICatalogService
{
    private const int MaxPageSize = 50;

    private readonly BookipediaDbContext _db;

    public CatalogService(BookipediaDbContext db)
    {
        _db = db;
    }

    public async Task<PagedResult<Book>> SearchAsync(CatalogQuery query, CancellationToken cancellationToken = default)
    {
        var pageSize = Math.Clamp(query.PageSize, 1, MaxPageSize);

        var books = _db.Books.AsNoTracking().Include(b => b.Category).AsQueryable();

        var term = query.Search?.Trim();
        if (!string.IsNullOrEmpty(term))
        {
            var pattern = term.ToLower();
            books = books.Where(b => b.Title.ToLower().Contains(pattern) || b.Author.ToLower().Contains(pattern));
        }

        var slug = query.CategorySlug?.Trim();
        if (!string.IsNullOrEmpty(slug))
        {
            books = books.Where(b => b.Category!.Slug == slug);
        }

        var totalCount = await books.CountAsync(cancellationToken);
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));

        // The PHP version trusted ?page and produced OFFSET -10 for page 0. Clamp instead.
        var page = Math.Clamp(query.Page, 1, totalPages);

        books = query.Sort switch
        {
            CatalogSort.PriceLowToHigh => books.OrderBy(b => b.Price).ThenBy(b => b.Title),
            CatalogSort.PriceHighToLow => books.OrderByDescending(b => b.Price).ThenBy(b => b.Title),
            CatalogSort.Newest => books.OrderByDescending(b => b.CreatedAt).ThenBy(b => b.Title),
            _ => books.OrderBy(b => b.Title)
        };

        var items = await books
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Book>(items, page, pageSize, totalCount);
    }

    public async Task<IReadOnlyList<Book>> GetBestSellersAsync(CancellationToken cancellationToken = default)
        => await _db.Books
            .AsNoTracking()
            .Include(b => b.Category)
            .Where(b => b.IsBestseller)
            .OrderBy(b => b.Id)
            .ToListAsync(cancellationToken);

    public async Task<Book?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => await _db.Books
            .AsNoTracking()
            .Include(b => b.Category)
            .FirstOrDefaultAsync(b => b.Id == id, cancellationToken);

    public async Task<IReadOnlyList<CategorySummary>> GetCategoriesAsync(CancellationToken cancellationToken = default)
        => await _db.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CategorySummary(c, c.Books.Count))
            .ToListAsync(cancellationToken);
}
