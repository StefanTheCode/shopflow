namespace ProductsApi.Domain;

// A percent-off discount for every product in one category, valid on whole UTC days.
public class Promotion
{
    public const decimal MinimumPrice = 1.00m;

    public int Id { get; set; }
    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;
    public int Percent { get; set; }

    // Both days inclusive, UTC dates.
    public DateOnly ValidFrom { get; set; }
    public DateOnly ValidTo { get; set; }

    public bool IsActiveOn(DateOnly date) => date >= ValidFrom && date <= ValidTo;

    // Products without a category (gift cards) never match a promotion.
    public bool AppliesTo(int? categoryId, DateOnly date) => categoryId == CategoryId && IsActiveOn(date);

    // Rounded to cents (half away from zero), never below $1.00 and never above the original price.
    public decimal ApplyTo(decimal price)
    {
        var discounted = Math.Round(price * (100 - Percent) / 100m, 2, MidpointRounding.AwayFromZero);
        return Math.Min(price, Math.Max(discounted, MinimumPrice));
    }
}
