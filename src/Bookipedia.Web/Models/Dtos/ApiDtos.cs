using System.ComponentModel.DataAnnotations;
using Bookipedia.Domain.Carting;
using Bookipedia.Domain.Catalog;
using Bookipedia.Domain.Entities;

namespace Bookipedia.Web.Models.Dtos;

// ---------------------------------------------------------------------------------------
// Responses. These are the API's own shapes on purpose: the JSON a phone app consumes is
// not the same thing as a Razor view model, and money leaves here as a number, not a
// formatted string, so the client can format it for its own culture.
// ---------------------------------------------------------------------------------------

public sealed record CategoryDto(int Id, string Name, string Slug, int BookCount)
{
    public static CategoryDto From(CategorySummary summary) =>
        new(summary.Category.Id, summary.Category.Name, summary.Category.Slug, summary.BookCount);
}

public sealed record BookDto(
    int Id,
    string Title,
    string Author,
    string? Isbn,
    CategoryDto? Category,
    decimal Price,
    decimal? ListPrice,
    decimal DiscountPercent,
    string ShortDescription,
    string Description,
    string? Language,
    int? PageCount,
    DateOnly? PublishedOn,
    string? Publisher,
    string? CoverImagePath,
    bool IsBestseller,
    int StockQuantity,
    bool InStock)
{
    public static BookDto From(Book book) => new(
        book.Id,
        book.Title,
        book.Author,
        book.Isbn,
        book.Category is null ? null : new CategoryDto(book.Category.Id, book.Category.Name, book.Category.Slug, 0),
        book.Price,
        book.ListPrice,
        book.DiscountPercent,
        book.ShortDescription,
        book.Description,
        book.Language,
        book.PageCount,
        book.PublishedOn,
        book.Publisher,
        book.CoverImagePath,
        book.IsBestseller,
        book.StockQuantity,
        book.StockQuantity > 0);
}

public sealed record PagedResponse<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount, int TotalPages, int FirstItemNumber, int LastItemNumber)
{
    public static PagedResponse<T> From<TSource>(PagedResult<TSource> page, Func<TSource, T> map) => new(
        page.Items.Select(map).ToList(),
        page.Page,
        page.PageSize,
        page.TotalCount,
        page.TotalPages,
        page.FirstItemNumber,
        page.LastItemNumber);
}

public sealed record CartItemDto(int BookId, string Title, string Author, string? CoverImagePath, decimal UnitPrice, int Quantity, decimal LineTotal, int StockQuantity);

public sealed record CartDto(
    IReadOnlyList<CartItemDto> Items,
    decimal Subtotal,
    decimal Shipping,
    decimal Total,
    int ItemCount,
    bool FreeShipping,
    decimal AmountUntilFreeShipping)
{
    public static CartDto From(IReadOnlyList<CartLine> lines, CartTotals totals) => new(
        lines.Select(l => new CartItemDto(l.BookId, l.Title, l.Author, l.CoverImagePath, l.UnitPrice, l.Quantity, l.LineTotal, l.StockQuantity)).ToList(),
        totals.Subtotal,
        totals.Shipping,
        totals.Total,
        totals.ItemCount,
        totals.HasFreeShipping,
        totals.AmountUntilFreeShipping);
}

public sealed record OrderItemDto(int BookId, string Title, decimal UnitPrice, int Quantity, decimal LineTotal);

public sealed record OrderDto(
    int Id,
    string OrderNumber,
    DateTime PlacedAt,
    string Status,
    decimal Subtotal,
    decimal ShippingCost,
    decimal Total,
    string ShipToName,
    string ShipToPhone,
    string ShipToAddress,
    string ShipToCity,
    string? ShipToPostalCode,
    IReadOnlyList<OrderItemDto> Items)
{
    public static OrderDto From(Order order) => new(
        order.Id,
        order.OrderNumber,
        order.PlacedAt,
        order.Status.ToString(),
        order.Subtotal,
        order.ShippingCost,
        order.Total,
        order.ShipToName,
        order.ShipToPhone,
        order.ShipToAddress,
        order.ShipToCity,
        order.ShipToPostalCode,
        order.Items.Select(i => new OrderItemDto(i.BookId, i.TitleSnapshot, i.UnitPrice, i.Quantity, i.LineTotal)).ToList());
}

public sealed record TokenResponse(string AccessToken, string TokenType, int ExpiresInSeconds, DateTime ExpiresAtUtc);

public sealed record ProfileDto(string Id, string Email, string FullName, string? Phone, string? Address, string? City, string? PostalCode, IReadOnlyList<string> Roles);

// ---------------------------------------------------------------------------------------
// Requests. Classes with attributes so [ApiController] can validate them and so the
// OpenAPI document shows the constraints (required, max length) next to each field.
// ---------------------------------------------------------------------------------------

public sealed class AddCartItemRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "bookId must be a real book id.")]
    public int BookId { get; set; }

    [Range(1, 99, ErrorMessage = "quantity must be between 1 and 99.")]
    public int Quantity { get; set; } = 1;
}

public sealed class UpdateCartItemRequest
{
    [Range(0, 99, ErrorMessage = "quantity must be between 0 and 99.")]
    public int Quantity { get; set; }
}

public sealed class CreateOrderRequest
{
    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required, MaxLength(20), Phone]
    public string Phone { get; set; } = string.Empty;

    [Required, MaxLength(200)]
    public string Address { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string City { get; set; } = string.Empty;

    [MaxLength(20)]
    public string? PostalCode { get; set; }
}

public sealed class TokenRequest
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}

public sealed class BookWriteRequest
{
    [Required, MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required, MaxLength(150)]
    public string Author { get; set; } = string.Empty;

    [MaxLength(20)]
    public string? Isbn { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "categoryId must be a real category id.")]
    public int CategoryId { get; set; }

    [Range(0.01, 10000)]
    public decimal Price { get; set; }

    [Range(0.01, 10000)]
    public decimal? ListPrice { get; set; }

    [Required, MaxLength(400)]
    public string ShortDescription { get; set; } = string.Empty;

    [Required]
    public string Description { get; set; } = string.Empty;

    [MaxLength(40)]
    public string? Language { get; set; }

    [Range(1, 100000)]
    public int? PageCount { get; set; }

    public DateOnly? PublishedOn { get; set; }

    [MaxLength(120)]
    public string? Publisher { get; set; }

    [MaxLength(260)]
    public string? CoverImagePath { get; set; }

    public bool IsBestseller { get; set; }

    [Range(0, 100000)]
    public int StockQuantity { get; set; }

    public BookWriteModel ToModel() => new(
        Title,
        Author,
        Isbn,
        CategoryId,
        Price,
        ListPrice,
        ShortDescription,
        Description,
        Language,
        PageCount,
        PublishedOn,
        Publisher,
        CoverImagePath,
        IsBestseller,
        StockQuantity);
}

public sealed class CategoryWriteRequest
{
    [Required, MaxLength(60)]
    public string Name { get; set; } = string.Empty;

    [Required, MaxLength(60), RegularExpression("^[a-z0-9]+(?:-[a-z0-9]+)*$", ErrorMessage = "slug must be lowercase words separated by single dashes, such as 'self-help'.")]
    public string Slug { get; set; } = string.Empty;
}
