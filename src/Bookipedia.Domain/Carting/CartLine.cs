namespace Bookipedia.Domain.Carting;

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
