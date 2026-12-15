namespace Bookipedia.Web.Models.Dtos;

/// <summary>Shape of the JSON the MVC cart endpoints return to wwwroot/js/app.js.</summary>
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
