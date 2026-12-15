namespace Bookipedia.Web.Services;

public interface IOrderService
{
    /// <summary>
    /// Turns the user's cart into an order inside a single transaction:
    /// order header, order lines with price snapshots, stock decrement and cart clear.
    /// </summary>
    Task<OrderResult> PlaceOrderAsync(string userId, CheckoutInput input, CancellationToken cancellationToken = default);
}
