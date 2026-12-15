namespace Bookipedia.Domain.Ordering;

/// <summary>The shipping form posted at checkout.</summary>
public record CheckoutInput(
    string Name,
    string Phone,
    string Address,
    string City,
    string? PostalCode);
