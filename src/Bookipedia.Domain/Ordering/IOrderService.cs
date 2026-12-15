using Bookipedia.Domain.Entities;

namespace Bookipedia.Domain.Ordering;

public interface IOrderService
{
    /// <summary>
    /// Turns the user's cart into an order inside a single transaction:
    /// order header, order lines with price snapshots, stock decrement and cart clear.
    /// </summary>
    Task<OrderResult> PlaceOrderAsync(string userId, CheckoutInput input, CancellationToken cancellationToken = default);

    /// <summary>Order history for one user, newest first, with its lines.</summary>
    Task<IReadOnlyList<Order>> GetOrdersAsync(string userId, CancellationToken cancellationToken = default);

    /// <summary>One order, but only if it belongs to that user.</summary>
    Task<Order?> GetOrderAsync(string userId, int orderId, CancellationToken cancellationToken = default);
}
