using Bookipedia.Web.Models.Entities;
using System.ComponentModel.DataAnnotations;

namespace Bookipedia.Web.Models.ViewModels;

public class BookFormViewModel
{
    public int Id { get; set; }

    [Required, MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required, MaxLength(150)]
    public string Author { get; set; } = string.Empty;

    [MaxLength(20)]
    [Display(Name = "ISBN")]
    public string? Isbn { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Pick a category.")]
    [Display(Name = "Category")]
    public int CategoryId { get; set; }

    [Range(0.01, 10000, ErrorMessage = "Enter a price between 0.01 and 10000.")]
    public decimal Price { get; set; }

    [Range(0.01, 10000, ErrorMessage = "Enter a list price between 0.01 and 10000.")]
    [Display(Name = "List price (optional)")]
    public decimal? ListPrice { get; set; }

    [Required, MaxLength(400)]
    [Display(Name = "Short description")]
    public string ShortDescription { get; set; } = string.Empty;

    [Required]
    public string Description { get; set; } = string.Empty;

    [MaxLength(40)]
    public string? Language { get; set; }

    [Range(1, 20000)]
    [Display(Name = "Page count")]
    public int? PageCount { get; set; }

    [Display(Name = "Published on")]
    [DataType(DataType.Date)]
    public DateOnly? PublishedOn { get; set; }

    [MaxLength(120)]
    public string? Publisher { get; set; }

    [Display(Name = "Best seller")]
    public bool IsBestseller { get; set; }

    [Range(0, 100000)]
    [Display(Name = "Stock quantity")]
    public int StockQuantity { get; set; }

    public string? CoverImagePath { get; set; }

    [Display(Name = "Cover image")]
    public IFormFile? CoverImage { get; set; }

    public IReadOnlyList<Category> Categories { get; set; } = Array.Empty<Category>();
}

public class CategoryFormViewModel
{
    public int Id { get; set; }

    [Required, MaxLength(60)]
    public string Name { get; set; } = string.Empty;

    [Required, MaxLength(60)]
    [Display(Name = "Slug")]
    [RegularExpression("^[a-z0-9]+(-[a-z0-9]+)*$", ErrorMessage = "Use lower-case letters, digits and single hyphens, e.g. self-help.")]
    public string Slug { get; set; } = string.Empty;
}

public class AdminOrdersViewModel
{
    public IReadOnlyList<Order> Orders { get; init; } = Array.Empty<Order>();
}
