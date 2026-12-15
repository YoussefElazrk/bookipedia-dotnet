using System.Security.Cryptography;
using Bookipedia.Domain.Carting;
using Bookipedia.Domain.Entities;
using Bookipedia.Domain.Ordering;
using Bookipedia.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Bookipedia.Infrastructure.Services;

public class OrderService : IOrderService
{
    private readonly BookipediaDbContext _db;
    private readonly ICartService _cart;
    private readonly ILogger<OrderService> _logger;

    public OrderService(BookipediaDbContext db, ICartService cart, ILogger<OrderService> logger)
    {
        _db = db;
        _cart = cart;
        _logger = logger;
    }

    public async Task<OrderResult> PlaceOrderAsync(string userId, CheckoutInput input, CancellationToken cancellationToken = default)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        var cartItems = await _db.CartItems
            .Include(c => c.Book)
            .Where(c => c.UserId == userId)
            .ToListAsync(cancellationToken);

        if (cartItems.Count == 0)
        {
            return OrderResult.Failed("Your cart is empty.");
        }

        foreach (var item in cartItems)
        {
            if (item.Book is null)
            {
                return OrderResult.Failed("One of the books in your cart is no longer available.");
            }

            if (item.Quantity > item.Book.StockQuantity)
            {
                return OrderResult.Failed(
                    $"Only {item.Book.StockQuantity} of \"{item.Book.Title}\" left in stock. Please update the quantity.");
            }
        }

        var totals = _cart.CalculateTotals(cartItems.Select(c => new CartLine(
            c.BookId, c.Book!.Title, c.Book.Author, c.Book.CoverImagePath, c.Book.Price, c.Quantity, c.Book.StockQuantity)));

        var order = new Order
        {
            UserId = userId,
            OrderNumber = GenerateOrderNumber(),
            PlacedAt = DateTime.UtcNow,
            Status = OrderStatus.Pending,
            Subtotal = totals.Subtotal,
            ShippingCost = totals.Shipping,
            Total = totals.Total,
            ShipToName = input.Name.Trim(),
            ShipToPhone = input.Phone.Trim(),
            ShipToAddress = input.Address.Trim(),
            ShipToCity = input.City.Trim(),
            ShipToPostalCode = string.IsNullOrWhiteSpace(input.PostalCode) ? null : input.PostalCode.Trim()
        };

        foreach (var item in cartItems)
        {
            order.Items.Add(new OrderItem
            {
                BookId = item.BookId,
                TitleSnapshot = item.Book!.Title,
                UnitPrice = item.Book.Price,
                Quantity = item.Quantity
            });

            item.Book.StockQuantity -= item.Quantity;
        }

        _db.Orders.Add(order);
        _db.CartItems.RemoveRange(cartItems);

        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        _logger.LogInformation("Order {OrderNumber} placed for user {UserId}: {Total}", order.OrderNumber, userId, order.Total);

        return OrderResult.Ok(order.Id, order.OrderNumber);
    }

    public async Task<IReadOnlyList<Order>> GetOrdersAsync(string userId, CancellationToken cancellationToken = default)
        => await _db.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.PlacedAt)
            .ToListAsync(cancellationToken);

    public async Task<Order?> GetOrderAsync(string userId, int orderId, CancellationToken cancellationToken = default)
        => await _db.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .ThenInclude(i => i.Book)
            .FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == userId, cancellationToken);

    private static string GenerateOrderNumber()
        => $"BP-{DateTime.UtcNow:yyyyMMdd}-{RandomNumberGenerator.GetHexString(6)}";
}
