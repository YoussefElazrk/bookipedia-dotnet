using System.Globalization;

namespace Bookipedia.Domain;

/// <summary>
/// Storefront money and shipping rules, bound from the "Store" configuration section.
/// Keeping the currency and the shipping rules here means no "$" is hardcoded in a view.
/// </summary>
public class StoreSettings
{
    public string CurrencyCulture { get; set; } = "en-US";

    public decimal ShippingCost { get; set; } = 4.99m;

    public decimal FreeShippingThreshold { get; set; } = 35.00m;

    public int MaxQuantityPerLine { get; set; } = 10;

    public string FormatPrice(decimal amount)
    {
        var culture = CultureInfo.GetCultureInfo(CurrencyCulture);
        return amount.ToString("C", culture);
    }
}
