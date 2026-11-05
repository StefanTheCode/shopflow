using ProductsApi.Domain;

namespace ProductsApi.Legacy.Pricing;

internal static class TierDiscount
{
    // Electronics get a smaller tier discount; regular customers get none.
    public static decimal PercentFor(CustomerTier tier, string categoryName)
    {
        var electronics = categoryName == "Electronics";
        return tier switch
        {
            CustomerTier.Gold => electronics ? 7 : 10,
            CustomerTier.Silver => electronics ? 3 : 5,
            _ => 0,
        };
    }
}

internal static class QuantityBreak
{
    // 11-49 items = 5% off, 50 or more = 8% off.
    // The old comment said "10 or more", the code has always started at 11 - kept as is.
    public static decimal PercentFor(int quantity) => quantity switch
    {
        >= 50 => 8,
        > 10 => 5,
        _ => 0,
    };
}
