using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

using Bookipedia.Domain.Entities;

namespace Bookipedia.Infrastructure.Identity;

/// <summary>
/// Application user. Identity supplies Id, Email, PhoneNumber and PasswordHash;
/// the properties below are the storefront's own profile fields.
/// </summary>
public class ApplicationUser : IdentityUser
{
    [MaxLength(100)]
    public string FullName { get; set; } = string.Empty;

    [MaxLength(200)]
    public string? Address { get; set; }

    [MaxLength(100)]
    public string? City { get; set; }

    [MaxLength(20)]
    public string? PostalCode { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();
    public ICollection<WishlistItem> WishlistItems { get; set; } = new List<WishlistItem>();
    public ICollection<Order> Orders { get; set; } = new List<Order>();
}
