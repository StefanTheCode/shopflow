using ProductsApi.Domain;
using ProductsApi.Legacy.Pricing;

namespace ProductsApi.Legacy;

// PricingEngine - moved over from the old monolith in 2019, refactored into small rules in 2026.
// The behaviour (including the odd parts) is locked by PricingEngineCharacterizationTests.
// The rules live in Legacy/Pricing/: coupons, tier discounts, quantity breaks, category caps.
public static class PricingEngine
{
    public static decimal Calculate(Product product, int quantity, CustomerTier tier, string? couponCode, DateTime? now = null)
    {
        var today = now ?? DateTime.Now; // server local time - kept for compatibility

        // gift cards are never discounted (legal said so)
        if (IsGiftCard(product))
        {
            return product.Price;
        }

        var categoryName = product.Category?.Name ?? "";
        var price = product.Price;
        decimal discountPercent = 0;

        // 1. coupon
        var code = couponCode?.ToUpper();
        var coupon = code is null ? null : CouponRules.Find(code);
        var couponResult = coupon is null ? CouponResult.NotApplied(price) : coupon.Apply(code!, price, tier, today);
        price = couponResult.Price;
        discountPercent += couponResult.DiscountPercent;

        // 2. tier
        discountPercent += TierDiscount.PercentFor(tier, categoryName);

        // 3. quantity break - unless the coupon says it doesn't stack (Black Friday)
        if (!couponResult.Applied || coupon!.StacksWithQuantityBreaks)
        {
            discountPercent += QuantityBreak.PercentFor(quantity);
        }

        // 4. category cap, minimum price, category adjustment
        var category = CategoryRules.For(categoryName);
        discountPercent = Math.Min(discountPercent, category.MaxDiscountPercent);

        price -= price * discountPercent / 100m;
        price = Math.Max(price, 1.00m); // minimum price
        price = category.AdjustFinalPrice(price);

        return Math.Round(price, 2); // MidpointRounding.ToEven (banker's rounding) - kept for compatibility
    }

    private static bool IsGiftCard(Product product) =>
        product.CategoryId == null && product.Name != null && product.Name.StartsWith("Gift Card");
}
