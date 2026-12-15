using Bookipedia.Domain.Catalog;
using Bookipedia.Domain.Carting;
using Bookipedia.Domain.Entities;
using System.ComponentModel.DataAnnotations;

namespace Bookipedia.Web.Models.ViewModels;

public class HomeViewModel
{
    public IReadOnlyList<Book> Bestsellers { get; init; } = Array.Empty<Book>();
}

public class CatalogViewModel
{
    public IReadOnlyList<Book> Books { get; init; } = Array.Empty<Book>();
    public IReadOnlyList<CategorySummary> Categories { get; init; } = Array.Empty<CategorySummary>();
    public string? Search { get; init; }
    public string? Category { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;
    public int TotalCount { get; init; }
    public int TotalPages { get; init; } = 1;

    public bool IsSearching => !string.IsNullOrWhiteSpace(Search);

    public bool IsFiltered => IsSearching || !string.IsNullOrWhiteSpace(Category);

    public int FirstItemNumber => TotalCount == 0 ? 0 : ((Page - 1) * PageSize) + 1;

    public int LastItemNumber => Math.Min(TotalCount, Page * PageSize);

    public bool HasPrevious => Page > 1;

    public bool HasNext => Page < TotalPages;
}

public class BestSellersViewModel
{
    public IReadOnlyList<Book> Books { get; init; } = Array.Empty<Book>();
}

public class BookDetailsViewModel
{
    public BookDetailsViewModel(Book book, bool isInWishlist)
    {
        Book = book;
        IsInWishlist = isInWishlist;
    }

    public Book Book { get; }
    public bool IsInWishlist { get; }
}

public class BookCardViewModel
{
    public BookCardViewModel(Book book, bool showBestsellerPill = false, string? pillClass = null, string? extraClass = null)
    {
        Book = book;
        ShowBestsellerPill = showBestsellerPill;
        PillClass = pillClass;
        ExtraClass = extraClass;
    }

    public Book Book { get; }
    public bool ShowBestsellerPill { get; }
    public string? PillClass { get; }
    public string? ExtraClass { get; }
}

public class WishlistViewModel
{
    public IReadOnlyList<Book> Books { get; init; } = Array.Empty<Book>();
}

public class CartViewModel
{
    public IReadOnlyList<CartLine> Lines { get; init; } = Array.Empty<CartLine>();
    public CartTotals Totals { get; init; } = new(0m, 0m, 0m, 0, 0m);
}

public class CheckoutViewModel
{
    [Required(ErrorMessage = "Enter the name the parcel is for.")]
    [MaxLength(100)]
    [Display(Name = "Full name")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter a phone number the courier can reach.")]
    [MaxLength(20)]
    [Phone(ErrorMessage = "That does not look like a phone number.")]
    [Display(Name = "Phone")]
    public string Phone { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter the street address.")]
    [MaxLength(200)]
    [Display(Name = "Street address")]
    public string Address { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter the city.")]
    [MaxLength(100)]
    [Display(Name = "City")]
    public string City { get; set; } = string.Empty;

    [MaxLength(20)]
    [Display(Name = "Postal code")]
    public string? PostalCode { get; set; }

    public IReadOnlyList<CartLine> Lines { get; set; } = Array.Empty<CartLine>();
    public CartTotals Totals { get; set; } = new(0m, 0m, 0m, 0, 0m);
}

public class OrderConfirmationViewModel
{
    public Order Order { get; init; } = new();
}

public class OrdersListViewModel
{
    public IReadOnlyList<Order> Orders { get; init; } = Array.Empty<Order>();
}
