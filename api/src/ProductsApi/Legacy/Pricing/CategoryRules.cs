namespace ProductsApi.Legacy.Pricing;

internal interface ICategoryRule
{
    decimal MaxDiscountPercent { get; }

    // Last step before rounding.
    decimal AdjustFinalPrice(decimal price) => price;
}

internal static class CategoryRules
{
    private static readonly ICategoryRule Default = new DefaultCategoryRule();

    private static readonly Dictionary<string, ICategoryRule> ByName = new()
    {
        ["Electronics"] = new ElectronicsRule(),
        ["Books"] = new BooksRule(),
        ["Outdoor"] = new OutdoorRule(),
    };

    public static ICategoryRule For(string categoryName) => ByName.GetValueOrDefault(categoryName, Default);
}

internal sealed class DefaultCategoryRule : ICategoryRule
{
    public decimal MaxDiscountPercent => 40;
}

internal sealed class ElectronicsRule : ICategoryRule
{
    public decimal MaxDiscountPercent => 15;
}

// Fixed book price law: max 5%.
internal sealed class BooksRule : ICategoryRule
{
    public decimal MaxDiscountPercent => 5;
}

// HACK kept from 2019: outdoor gear over 100 always ends in .99 (pricing team request) - this can raise the price.
internal sealed class OutdoorRule : ICategoryRule
{
    public decimal MaxDiscountPercent => 40;

    public decimal AdjustFinalPrice(decimal price) => price > 100 ? Math.Floor(price) + 0.99m : price;
}
