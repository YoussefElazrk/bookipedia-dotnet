namespace Bookipedia.Domain.Ordering;

public record OrderResult(bool Success, string? Error, int? OrderId, string? OrderNumber)
{
    public static OrderResult Ok(int orderId, string orderNumber) => new(true, null, orderId, orderNumber);

    public static OrderResult Failed(string error) => new(false, error, null, null);
}
