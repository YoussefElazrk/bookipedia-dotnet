using Bookipedia.Domain;
using Bookipedia.Domain.Carting;
using Bookipedia.Infrastructure.Services;
using Microsoft.Extensions.Logging.Abstractions;

namespace Bookipedia.Tests;

public class CartServiceTests
{
    private static StoreSettings Store() => new()
    {
        CurrencyCulture = "en-US",
        ShippingCost = 4.99m,
        FreeShippingThreshold = 35.00m,
        MaxQuantityPerLine = 10
    };

    [Fact]
    public void CalculateTotals_ChargesShippingBelowTheThreshold()
    {
        using var db = new TestDatabase();
        var cart = new CartService(db.Context, Store());

        var totals = cart.CalculateTotals(new[]
        {
            new CartLine(1, "A", "Author", null, 10m, 2, 10)
        });

        Assert.Equal(20m, totals.Subtotal);
        Assert.Equal(4.99m, totals.Shipping);
        Assert.Equal(24.99m, totals.Total);
        Assert.Equal(2, totals.ItemCount);
        Assert.Equal(15.00m, totals.AmountUntilFreeShipping);
        Assert.False(totals.HasFreeShipping);
    }

    [Fact]
    public void CalculateTotals_IsFreeShippingAtTheThreshold()
    {
        using var db = new TestDatabase();
        var cart = new CartService(db.Context, Store());

        var totals = cart.CalculateTotals(new[]
        {
            new CartLine(1, "A", "Author", null, 17.50m, 2, 10)
        });

        Assert.Equal(35.00m, totals.Subtotal);
        Assert.Equal(0m, totals.Shipping);
        Assert.Equal(35.00m, totals.Total);
        Assert.True(totals.HasFreeShipping);
        Assert.Equal(0m, totals.AmountUntilFreeShipping);
    }

    [Fact]
    public void CalculateTotals_EmptyCartHasNoShipping()
    {
        using var db = new TestDatabase();
        var cart = new CartService(db.Context, Store());

        var totals = cart.CalculateTotals(Array.Empty<CartLine>());

        Assert.Equal(0m, totals.Subtotal);
        Assert.Equal(0m, totals.Shipping);
        Assert.Equal(0m, totals.Total);
        Assert.Equal(0, totals.ItemCount);
    }

    [Fact]
    public async Task Add_StopsAtStockAndAtThePerLineCap()
    {
        using var db = new TestDatabase();
        var user = db.SeedUser();
        var book = db.SeedBook(stock: 3);
        var cart = new CartService(db.Context, Store());

        await cart.AddAsync(user.Id, book.Id, 5);
        var lines = await cart.GetLinesAsync(user.Id);

        Assert.Single(lines);
        Assert.Equal(3, lines[0].Quantity);

        // The per-line cap is 10, stock is 3, so adding more cannot push past 3.
        await cart.AddAsync(user.Id, book.Id, 5);
        lines = await cart.GetLinesAsync(user.Id);
        Assert.Equal(3, lines[0].Quantity);
    }

    [Fact]
    public async Task SetQuantity_NeverGoesBelowOne()
    {
        using var db = new TestDatabase();
        var user = db.SeedUser();
        var book = db.SeedBook(stock: 8);
        var cart = new CartService(db.Context, Store());

        await cart.AddAsync(user.Id, book.Id, 2);
        await cart.SetQuantityAsync(user.Id, book.Id, 0);

        var lines = await cart.GetLinesAsync(user.Id);
        Assert.Equal(1, lines[0].Quantity);
    }

    [Fact]
    public async Task SetQuantity_CannotExceedStock()
    {
        using var db = new TestDatabase();
        var user = db.SeedUser();
        var book = db.SeedBook(stock: 4);
        var cart = new CartService(db.Context, Store());

        await cart.AddAsync(user.Id, book.Id, 1);
        await cart.SetQuantityAsync(user.Id, book.Id, 99);

        var lines = await cart.GetLinesAsync(user.Id);
        Assert.Equal(4, lines[0].Quantity);
    }

    [Fact]
    public async Task CartsAreSeparatePerUser()
    {
        using var db = new TestDatabase();
        var first = db.SeedUser("user-1");
        var second = db.SeedUser("user-2");
        var book = db.SeedBook();
        var cart = new CartService(db.Context, Store());

        await cart.AddAsync(first.Id, book.Id, 2);

        Assert.Equal(2, await cart.GetItemCountAsync(first.Id));
        Assert.Equal(0, await cart.GetItemCountAsync(second.Id));
    }

    [Fact]
    public async Task Remove_DeletesTheLine()
    {
        using var db = new TestDatabase();
        var user = db.SeedUser();
        var book = db.SeedBook();
        var cart = new CartService(db.Context, Store());

        await cart.AddAsync(user.Id, book.Id, 1);
        await cart.RemoveAsync(user.Id, book.Id);

        Assert.Empty(await cart.GetLinesAsync(user.Id));
    }
}
