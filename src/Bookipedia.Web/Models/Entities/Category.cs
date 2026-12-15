using System.ComponentModel.DataAnnotations;

namespace Bookipedia.Web.Models.Entities;

/// <summary>
/// Genre. Replaces the free-text genre that the PHP version hid inside books.details.
/// </summary>
public class Category
{
    public int Id { get; set; }

    [Required, MaxLength(60)]
    public string Name { get; set; } = string.Empty;

    [Required, MaxLength(60)]
    public string Slug { get; set; } = string.Empty;

    public ICollection<Book> Books { get; set; } = new List<Book>();
}
