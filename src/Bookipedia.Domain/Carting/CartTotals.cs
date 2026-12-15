namespace Bookipedia.Domain.Carting;

/// <summary>
/// Money for a whole cart. This is the one place the store's arithmetic lives, so the
/// MVC site, the REST API and the tests can never disagree about a total.
/// Pure calculation: no database, no HTTP, no logging.
/// </summary>
public sealed record CartTotals(
    decimal Subtotal,
    decimal Shipping,
    decimal Total,
    int ItemCount,
    decimal AmountUntilFreeShipping)
{
    public bool HasFreeShipping => Shipping == 0m;

    public static CartTotals Empty { get; } = new(0m, 0m, 0m, 0, 0m);

    public static CartTotals Calculate(IEnumerable<CartLine> lines, StoreSettings settings)
    {
        var list = lines as IReadOnlyCollection<CartLine> ?? lines.ToList();

        var itemCount = list.Sum(l => l.Quantity);

        // Money rounds half away from zero, and every later step uses the rounded
        // numbers, so the subtotal on the screen plus the shipping always equals the total.
        var subtotal = decimal.Round(list.Sum(l => l.LineTotal), 2, MidpointRounding.AwayFromZero);
        var qualifiesForFreeShipping = subtotal >= settings.FreeShippingThreshold;
        var shipping = subtotal <= 0m || qualifiesForFreeShipping
            ? 0m
            : decimal.Round(settings.ShippingCost, 2, MidpointRounding.AwayFromZero);
        var remaining = subtotal <= 0m || qualifiesForFreeShipping
            ? 0m
            : decimal.Round(settings.FreeShippingThreshold - subtotal, 2, MidpointRounding.AwayFromZero);

        return new CartTotals(
            Subtotal: subtotal,
            Shipping: shipping,
            Total: subtotal + shipping,
            ItemCount: itemCount,
            AmountUntilFreeShipping: remaining);
    }
}
