using Bookipedia.Web.Data;
using Bookipedia.Web.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace Bookipedia.Web.Services;

public class CartService : ICartService
{
    private readonly BookipediaDbContext _db;
    private readonly StoreSettings _store;

    public CartService(BookipediaDbContext db, StoreSettings store)
    {
        _db = db;
        _store = store;
    }

    public async Task<int> GetItemCountAsync(string userId, CancellationToken cancellationToken = default)
        => await _db.CartItems
            .Where(c => c.UserId == userId)
            .SumAsync(c => (int?)c.Quantity, cancellationToken) ?? 0;

    public async Task<IReadOnlyList<CartLine>> GetLinesAsync(string userId, CancellationToken cancellationToken = default)
    {
        var items = await _db.CartItems
            .AsNoTracking()
            .Where(c => c.UserId == userId)
            .OrderBy(c => c.AddedAt)
            .Select(c => new
            {
                c.BookId,
                c.Quantity,
                Title = c.Book!.Title,
                Author = c.Book!.Author,
                CoverImagePath = c.Book!.CoverImagePath,
                UnitPrice = c.Book!.Price,
                StockQuantity = c.Book!.StockQuantity
            })
            .ToListAsync(cancellationToken);

        return items
            .Select(i => new CartLine(i.BookId, i.Title, i.Author, i.CoverImagePath, i.UnitPrice, i.Quantity, i.StockQuantity))
            .ToList();
    }

    public async Task<CartTotals> GetTotalsAsync(string userId, CancellationToken cancellationToken = default)
        => CalculateTotals(await GetLinesAsync(userId, cancellationToken));

    public async Task<CartOperationResult> AddAsync(string userId, int bookId, int quantity, CancellationToken cancellationToken = default)
    {
        var book = await _db.Books.FirstOrDefaultAsync(b => b.Id == bookId, cancellationToken);
        if (book is null)
        {
            return CartOperationResult.Failed("That book is no longer in the catalogue.");
        }

        if (book.StockQuantity <= 0)
        {
            return CartOperationResult.Failed("That title is out of stock.");
        }

        var maxPerLine = Math.Min(book.StockQuantity, _store.MaxQuantityPerLine);
        var wanted = Math.Max(quantity, 1);

        var item = await _db.CartItems.FirstOrDefaultAsync(c => c.UserId == userId && c.BookId == bookId, cancellationToken);
        if (item is null)
        {
            _db.CartItems.Add(new CartItem
            {
                UserId = userId,
                BookId = bookId,
                Quantity = Math.Min(wanted, maxPerLine)
            });
        }
        else
        {
            item.Quantity = Math.Min(item.Quantity + wanted, maxPerLine);
        }

        await _db.SaveChangesAsync(cancellationToken);
        return CartOperationResult.Ok(await GetItemCountAsync(userId, cancellationToken));
    }

    public async Task<CartOperationResult> SetQuantityAsync(string userId, int bookId, int quantity, CancellationToken cancellationToken = default)
    {
        var item = await _db.CartItems
            .Include(c => c.Book)
            .FirstOrDefaultAsync(c => c.UserId == userId && c.BookId == bookId, cancellationToken);

        if (item is null || item.Book is null)
        {
            return CartOperationResult.Failed("That item is not in your cart.");
        }

        var maxPerLine = Math.Min(item.Book.StockQuantity, _store.MaxQuantityPerLine);
        if (maxPerLine <= 0)
        {
            _db.CartItems.Remove(item);
            await _db.SaveChangesAsync(cancellationToken);
            return CartOperationResult.Failed("That title just went out of stock and was removed from your cart.",
                await GetItemCountAsync(userId, cancellationToken));
        }

        item.Quantity = Math.Clamp(quantity, 1, maxPerLine);
        await _db.SaveChangesAsync(cancellationToken);
        return CartOperationResult.Ok(await GetItemCountAsync(userId, cancellationToken));
    }

    public async Task<CartOperationResult> RemoveAsync(string userId, int bookId, CancellationToken cancellationToken = default)
    {
        var item = await _db.CartItems.FirstOrDefaultAsync(c => c.UserId == userId && c.BookId == bookId, cancellationToken);
        if (item is not null)
        {
            _db.CartItems.Remove(item);
            await _db.SaveChangesAsync(cancellationToken);
        }

        return CartOperationResult.Ok(await GetItemCountAsync(userId, cancellationToken));
    }

    public CartTotals CalculateTotals(IEnumerable<CartLine> lines)
    {
        var list = lines as IReadOnlyCollection<CartLine> ?? lines.ToList();

        var subtotal = list.Sum(l => l.LineTotal);
        var itemCount = list.Sum(l => l.Quantity);
        var shipping = subtotal <= 0m || subtotal >= _store.FreeShippingThreshold ? 0m : _store.ShippingCost;
        var remaining = subtotal >= _store.FreeShippingThreshold || subtotal <= 0m
            ? 0m
            : _store.FreeShippingThreshold - subtotal;

        return new CartTotals(
            Subtotal: decimal.Round(subtotal, 2),
            Shipping: decimal.Round(shipping, 2),
            Total: decimal.Round(subtotal + shipping, 2),
            ItemCount: itemCount,
            AmountUntilFreeShipping: decimal.Round(remaining, 2));
    }
}
