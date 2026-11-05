using ProductsApi.Domain;

namespace ProductsApi.Legacy.Pricing;

// What a coupon did: a new price (WELCOME10 takes money off directly) and/or extra percent off.
internal readonly record struct CouponResult(decimal Price, decimal DiscountPercent, bool Applied)
{
    public static CouponResult NotApplied(decimal price) => new(price, 0, false);
}

internal interface ICouponRule
{
    // Codes arrive upper-cased.
    bool Matches(string code);

    // Black Friday does not stack with quantity breaks (marketing decision 2023).
    bool StacksWithQuantityBreaks => true;

    CouponResult Apply(string code, decimal price, CustomerTier tier, DateTime today);
}

internal static class CouponRules
{
    // Checked in this order, first match wins (same as the old if/else chain).
    private static readonly ICouponRule[] Rules =
    [
        new Welcome10Coupon(),
        new Vip20Coupon(),
        new BlackFridayCoupon(),
        new StaffCoupon(),
    ];

    public static ICouponRule? Find(string code) => Rules.FirstOrDefault(rule => rule.Matches(code));
}

// Welcome coupon only for regular customers, taken off the price before any percent discount.
internal sealed class Welcome10Coupon : ICouponRule
{
    public bool Matches(string code) => code == "WELCOME10";

    public CouponResult Apply(string code, decimal price, CustomerTier tier, DateTime today) =>
        tier == CustomerTier.Regular
            ? new CouponResult(price - (price * 0.10m), 0, true)
            : CouponResult.NotApplied(price);
}

// Gold only; other tiers are silently ignored (ticket #311). The only code that is trimmed.
internal sealed class Vip20Coupon : ICouponRule
{
    public bool Matches(string code) => code.Trim() == "VIP20";

    public CouponResult Apply(string code, decimal price, CustomerTier tier, DateTime today) =>
        tier == CustomerTier.Gold
            ? new CouponResult(price, 20, true)
            : CouponResult.NotApplied(price);
}

// 27-30 November of any year.
internal sealed class BlackFridayCoupon : ICouponRule
{
    public bool Matches(string code) => code == "BLACKFRIDAY";

    public bool StacksWithQuantityBreaks => false;

    public CouponResult Apply(string code, decimal price, CustomerTier tier, DateTime today) =>
        today.Month == 11 && today.Day >= 27 && today.Day <= 30
            ? new CouponResult(price, 25, true)
            : CouponResult.NotApplied(price);
}

// Staff codes look like STAFF-1234; the number must be between 1000 and 9999, both excluded.
internal sealed class StaffCoupon : ICouponRule
{
    private const string Prefix = "STAFF-";

    public bool Matches(string code) => code.StartsWith(Prefix);

    public CouponResult Apply(string code, decimal price, CustomerTier tier, DateTime today) =>
        int.TryParse(code[Prefix.Length..], out var number) && number > 1000 && number < 9999
            ? new CouponResult(price, 30, true)
            : CouponResult.NotApplied(price);
}
