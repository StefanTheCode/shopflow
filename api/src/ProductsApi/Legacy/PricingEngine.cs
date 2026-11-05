using ProductsApi.Domain;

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

        // ---- coupons (part 1) ----
        if (couponCode != null)
        {
            var code = couponCode.ToUpper();

            if (code == "WELCOME10")
            {
                // welcome coupon only for regular customers, applied before tier stuff
                if (tier == CustomerTier.Regular)
                {
                    price = price - (price * 0.10m);
                    couponApplied = true;
                }
            }
            else if (code.Trim() == "VIP20")
            {
                if (tier == CustomerTier.Gold)
                {
                    discountPercent = discountPercent + 20;
                    couponApplied = true;
                }
                else
                {
                    // silently ignored, see ticket #311
                }
            }
            else if (code == "BLACKFRIDAY")
            {
                if (today.Month == 11 && today.Day >= 27 && today.Day <= 30)
                {
                    discountPercent = discountPercent + 25;
                    couponApplied = true;
                }
            }
            else if (code.StartsWith("STAFF-"))
            {
                // staff codes look like STAFF-1234
                var digits = code.Substring(6);
                int number;
                if (int.TryParse(digits, out number))
                {
                    if (number > 1000 && number < 9999)
                    {
                        discountPercent = discountPercent + 30;
                        couponApplied = true;
                    }
                }
            }
        }

        // ---- tier discounts ----
        if (tier == CustomerTier.Gold)
        {
            if (categoryName == "Electronics")
            {
                discountPercent = discountPercent + 7;
            }
            else
            {
                discountPercent = discountPercent + 10;
            }
        }
        else if (tier == CustomerTier.Silver)
        {
            if (categoryName == "Electronics")
            {
                discountPercent = discountPercent + 3;
            }
            else
            {
                discountPercent = discountPercent + 5;
            }
        }
        else
        {
            // regular customers get nothing here
        }

        // ---- quantity breaks ----
        // 10 or more items = 5% off, 50 or more = 8% off
        if (quantity > 10)
        {
            if (quantity >= 50)
            {
                discountPercent = discountPercent + 8;
            }
            else
            {
                discountPercent = discountPercent + 5;
            }
        }

        // black friday does not stack with quantity breaks (marketing decision 2023)
        if (couponApplied && couponCode != null && couponCode.ToUpper() == "BLACKFRIDAY")
        {
            if (quantity > 10)
            {
                if (quantity >= 50)
                {
                    discountPercent = discountPercent - 8;
                }
                else
                {
                    discountPercent = discountPercent - 5;
                }
            }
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
