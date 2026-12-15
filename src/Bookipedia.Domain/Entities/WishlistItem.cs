namespace Bookipedia.Domain.Entities;

public class WishlistItem
{
    public int Id { get; set; }

    public string UserId { get; set; } = string.Empty;
    public int BookId { get; set; }
    public Book? Book { get; set; }

    public DateTime AddedAt { get; set; } = DateTime.UtcNow;
}
