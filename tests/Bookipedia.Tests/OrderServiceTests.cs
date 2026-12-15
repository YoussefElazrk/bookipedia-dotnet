using Bookipedia.Domain;
using Bookipedia.Domain.Carting;
using Bookipedia.Domain.Entities;
using Bookipedia.Domain.Ordering;
using Bookipedia.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Bookipedia.Tests;

public class OrderServiceTests
{
    private static readonly StoreSettings Store = new()
    {
        CurrencyCulture = "en-US",
        ShippingCost = 4.99m,
        FreeShippingThreshold = 35.00m,
        MaxQuantityPerLine = 10
    };

    private static readonly CheckoutInput Address = new("Test Reader", "+201000000000", "12 Nile Street", "Cairo", "11511");

    private static (CartService Cart, OrderService Orders) Build(TestDatabase db)
    {
        var cart = new CartService(db.Context, Store);
        var orders = new OrderService(db.Context, cart, NullLogger<OrderService>.Instance);
        return (cart, orders);
    }

    [Fact]
    public async Task PlaceOrder_WritesHeaderLinesAndClearsTheCart()
    {
        using var db = new TestDatabase();
        var user = db.SeedUser();
        var book = db.SeedBook(price: 10m, stock: 5);
        var (cart, orders) = Build(db);

        await cart.AddAsync(user.Id, book.Id, 2);
        var result = await orders.PlaceOrderAsync(user.Id, Address);

        Assert.True(result.Success);
        Assert.NotNull(result.OrderNumber);

        var order = await db.Context.Orders.Include(o => o.Items).SingleAsync();
        Assert.Equal(2, order.Items.Count == 1 ? order.Items.Single().Quantity : 0);
        Assert.Equal(20m, order.Subtotal);
        Assert.Equal(4.99m, order.ShippingCost);
        Assert.Equal(24.99m, order.Total);
        Assert.Equal("Test Reader", order.ShipToName);
        Assert.Equal(OrderStatus.Pending, order.Status);

        Assert.Empty(await cart.GetLinesAsync(user.Id));
        Assert.Equal(3, (await db.Context.Books.SingleAsync()).StockQuantity);
    }

    [Fact]
    public async Task PlaceOrder_SecondSubmitDoesNotCreateASecondOrder()
    {
        using var db = new TestDatabase();
        var user = db.SeedUser();
        var book = db.SeedBook();
        var (cart, orders) = Build(db);

        await cart.AddAsync(user.Id, book.Id, 1);
        var first = await orders.PlaceOrderAsync(user.Id, Address);
        var second = await orders.PlaceOrderAsync(user.Id, Address);

        Assert.True(first.Success);
        Assert.False(second.Success);
        Assert.Equal(1, await db.Context.Orders.CountAsync());
    }

    [Fact]
    public async Task PlaceOrder_RefusesWhenStockRanOut()
    {
        using var db = new TestDatabase();
        var user = db.SeedUser();
        var book = db.SeedBook(stock: 5);
        var (cart, orders) = Build(db);

        await cart.AddAsync(user.Id, book.Id, 3);

        // Someone else buys the last copies before this checkout completes.
        var tracked = await db.Context.Books.SingleAsync();
        tracked.StockQuantity = 1;
        await db.Context.SaveChangesAsync();

        var result = await orders.PlaceOrderAsync(user.Id, Address);

        Assert.False(result.Success);
        Assert.Contains("stock", result.Error!, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, await db.Context.Orders.CountAsync());
        Assert.Equal(3, (await cart.GetLinesAsync(user.Id)).Single().Quantity);
    }

    [Fact]
    public async Task OrderHistory_KeepsThePriceTheBuyerPaid()
    {
        using var db = new TestDatabase();
        var user = db.SeedUser();
        var book = db.SeedBook(price: 10m);
        var (cart, orders) = Build(db);

        await cart.AddAsync(user.Id, book.Id, 1);
        await orders.PlaceOrderAsync(user.Id, Address);

        book.Price = 99m;
        await db.Context.SaveChangesAsync();

        var line = await db.Context.OrderItems.SingleAsync();
        Assert.Equal(10m, line.UnitPrice);
        Assert.Equal("Test Book", line.TitleSnapshot);
    }

    [Fact]
    public async Task PlaceOrder_OnAnEmptyCartFails()
    {
        using var db = new TestDatabase();
        var user = db.SeedUser();
        var (_, orders) = Build(db);

        var result = await orders.PlaceOrderAsync(user.Id, Address);

        Assert.False(result.Success);
        Assert.Equal(0, await db.Context.Orders.CountAsync());
    }
}
