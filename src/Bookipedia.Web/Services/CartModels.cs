namespace Bookipedia.Web.Services;

/// <summary>One row of the cart, joined with the book it points at.</summary>
public record CartLine(
    int BookId,
    string Title,
    string Author,
    string? CoverImagePath,
    decimal UnitPrice,
    int Quantity,
    int StockQuantity)
{
    public decimal LineTotal => UnitPrice * Quantity;
}

/// <summary>Money for a whole cart. Calculated in exactly one place: CartService.CalculateTotals.</summary>
public record CartTotals(decimal Subtotal, decimal Shipping, decimal Total, int ItemCount, decimal AmountUntilFreeShipping)
{
    public bool HasFreeShipping => Shipping == 0m;
}

/// <summary>Outcome of a cart mutation, with enough data for the JSON endpoints.</summary>
public record CartOperationResult(bool Success, string? Error, int ItemCount)
{
    public static CartOperationResult Ok(int itemCount) => new(true, null, itemCount);

    public static CartOperationResult Failed(string error, int itemCount = 0) => new(false, error, itemCount);
}

/// <summary>The shipping form posted at checkout.</summary>
public record CheckoutInput(
    string Name,
    string Phone,
    string Address,
    string City,
    string? PostalCode);

public record OrderResult(bool Success, string? Error, int? OrderId, string? OrderNumber)
{
    public static OrderResult Ok(int orderId, string orderNumber) => new(true, null, orderId, orderNumber);

    public static OrderResult Failed(string error) => new(false, error, null, null);
}

/// <summary>Shape of the JSON the cart endpoints return to wwwroot/js/app.js.</summary>
public record CartSummaryDto(
    bool Success,
    string? Message,
    int CartCount,
    string Subtotal,
    string Shipping,
    string Total,
    bool HasFreeShipping,
    string AmountUntilFreeShipping);

/// <summary>Same as <see cref="CartSummaryDto"/> plus the row values a quantity change has to repaint.</summary>
public record CartLineUpdateDto(
    bool Success,
    string? Message,
    int CartCount,
    string Subtotal,
    string Shipping,
    string Total,
    int Quantity,
    string LineTotal);
