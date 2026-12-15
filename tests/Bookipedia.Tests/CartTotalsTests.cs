using Bookipedia.Domain;
using Bookipedia.Domain.Carting;

namespace Bookipedia.Tests;

/// <summary>
/// The cart arithmetic is a pure function on purpose: these tests need no database,
/// no HTTP and no container.
/// </summary>
public class CartTotalsTests
{
    private static readonly StoreSettings Store = new()
    {
        CurrencyCulture = "en-US",
        ShippingCost = 4.99m,
        FreeShippingThreshold = 35.00m,
        MaxQuantityPerLine = 10
    };

    private static CartLine Line(decimal price, int quantity) => new(1, "A", "Author", null, price, quantity, 99);

    [Fact]
    public void Calculate_RoundsToTwoDecimals()
    {
        var totals = CartTotals.Calculate(new[] { Line(10.005m, 3) }, Store);

        Assert.Equal(30.02m, totals.Subtotal);
        Assert.Equal(35.01m, totals.Total);
    }

    [Fact]
    public void Calculate_ChargesShippingJustBelowTheThreshold()
    {
        var totals = CartTotals.Calculate(new[] { Line(34.99m, 1) }, Store);

        Assert.Equal(4.99m, totals.Shipping);
        Assert.Equal(0.01m, totals.AmountUntilFreeShipping);
    }

    [Fact]
    public void Calculate_ChargesNothingOnAnEmptyCart()
    {
        var totals = CartTotals.Calculate(Array.Empty<CartLine>(), Store);

        Assert.Equal(CartTotals.Empty, totals);
    }

    [Fact]
    public void Calculate_CountsEveryCopyNotEveryLine()
    {
        var totals = CartTotals.Calculate(new[] { Line(5m, 3), Line(5m, 2) }, Store);

        Assert.Equal(5, totals.ItemCount);
        Assert.Equal(25m, totals.Subtotal);
    }

    [Fact]
    public void Calculate_AppliesTheSettingsItIsGiven()
    {
        var cheapShipping = new StoreSettings { ShippingCost = 1m, FreeShippingThreshold = 100m };

        var totals = CartTotals.Calculate(new[] { Line(20m, 1) }, cheapShipping);

        Assert.Equal(1m, totals.Shipping);
        Assert.Equal(21m, totals.Total);
    }
}
