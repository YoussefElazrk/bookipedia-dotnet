using System.ComponentModel.DataAnnotations;

namespace Bookipedia.Web.Models.Entities;

public class Book
{
    public int Id { get; set; }

    [Required, MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required, MaxLength(150)]
    public string Author { get; set; } = string.Empty;

    [MaxLength(20)]
    public string? Isbn { get; set; }

    public int CategoryId { get; set; }
    public Category? Category { get; set; }

    /// <summary>Selling price. Money is decimal, never double.</summary>
    [Range(0.01, 10000)]
    public decimal Price { get; set; }

    /// <summary>Optional "was" price. The discount is computed, never stored.</summary>
    [Range(0.01, 10000)]
    public decimal? ListPrice { get; set; }

    [MaxLength(400)]
    public string ShortDescription { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    [MaxLength(40)]
    public string? Language { get; set; }

    public int? PageCount { get; set; }

    public DateOnly? PublishedOn { get; set; }

    [MaxLength(120)]
    public string? Publisher { get; set; }

    [MaxLength(260)]
    public string? CoverImagePath { get; set; }

    public bool IsBestseller { get; set; }

    public int StockQuantity { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Percentage off ListPrice, or 0 when there is no discount.</summary>
    public decimal DiscountPercent =>
        ListPrice.HasValue && ListPrice.Value > Price
            ? Math.Round((1 - (Price / ListPrice.Value)) * 100, 0, MidpointRounding.AwayFromZero)
            : 0;
}
