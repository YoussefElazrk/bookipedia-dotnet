namespace Bookipedia.Web.Models.Entities;

public class WishlistItem
{
    public int Id { get; set; }

    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    public int BookId { get; set; }
    public Book? Book { get; set; }

    public DateTime AddedAt { get; set; } = DateTime.UtcNow;
}
