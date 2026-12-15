namespace Bookipedia.Web.Models.Entities;

public enum OrderStatus
{
    Pending = 0,
    Processing = 1,
    Shipped = 2,
    Delivered = 3,
    Cancelled = 4
}

public class Order
{
    public int Id { get; set; }

    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    public string OrderNumber { get; set; } = string.Empty;

    public DateTime PlacedAt { get; set; } = DateTime.UtcNow;

    public OrderStatus Status { get; set; } = OrderStatus.Pending;

    public decimal Subtotal { get; set; }
    public decimal ShippingCost { get; set; }
    public decimal Total { get; set; }

    // Shipping details are copied at checkout so later profile edits never rewrite history.
    public string ShipToName { get; set; } = string.Empty;
    public string ShipToPhone { get; set; } = string.Empty;
    public string ShipToAddress { get; set; } = string.Empty;
    public string ShipToCity { get; set; } = string.Empty;
    public string? ShipToPostalCode { get; set; }

    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
}
