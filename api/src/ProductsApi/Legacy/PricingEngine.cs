using ProductsApi.Domain;
using ProductsApi.Legacy.Pricing;

namespace ProductsApi.Legacy;

// PricingEngine - moved over from the old monolith in 2019.
// Nobody fully remembers every rule in here. It works, finance trusts the numbers,
// and there are no tests. Change with care.
public static class PricingEngine
{
    public static decimal Calculate(Product product, int quantity, CustomerTier tier, string? couponCode, DateTime? now = null)
    {
        var today = now ?? DateTime.Now;
        decimal price = product.Price;
        decimal discountPercent = 0;
        bool isGiftCard = false;
        bool couponApplied = false;
        string categoryName = "";

        if (product.Category != null)
        {
            categoryName = product.Category.Name;
        }

        // gift cards are never discounted (legal said so)
        if (product.CategoryId == null)
        {
            if (product.Name != null && product.Name.StartsWith("Gift Card"))
            {
                isGiftCard = true;
            }
        }

        if (isGiftCard)
        {
            return product.Price;
        }

        // ---- coupons ----
        ICouponRule? coupon = null;
        if (couponCode != null)
        {
            var code = couponCode.ToUpper();
            coupon = CouponRules.Find(code);

            if (coupon != null)
            {
                var result = coupon.Apply(code, price, tier, today);
                price = result.Price;
                discountPercent = discountPercent + result.DiscountPercent;
                couponApplied = result.Applied;
            }
        }

        discountPercent = discountPercent + TierDiscount.PercentFor(tier, categoryName);

        // some coupons (Black Friday) do not stack with quantity breaks
        var stacksWithQuantityBreaks = !(couponApplied && coupon is { StacksWithQuantityBreaks: false });
        if (stacksWithQuantityBreaks)
        {
            discountPercent = discountPercent + QuantityBreak.PercentFor(quantity);
        }

        // ---- category caps ----
        if (categoryName == "Electronics")
        {
            if (discountPercent > 15)
            {
                discountPercent = 15;
            }
        }
        else if (categoryName == "Books")
        {
            // books: fixed price law, max 5%
            if (discountPercent > 5)
            {
                discountPercent = 5;
            }
        }
        else
        {
            if (discountPercent > 40)
            {
                discountPercent = 40;
            }
        }

        price = price - (price * discountPercent / 100m);

        // ---- minimum price ----
        if (price < 1.00m)
        {
            price = 1.00m;
        }

        // HACK: outdoor gear over 100 always ends in .99 (pricing team request)
        if (categoryName == "Outdoor")
        {
            if (price > 100)
            {
                price = Math.Floor(price) + 0.99m;
            }
        }

        price = Math.Round(price, 2);

        return price;
    }
}
