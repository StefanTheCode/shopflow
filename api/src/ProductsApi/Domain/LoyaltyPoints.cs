namespace ProductsApi.Domain;

// Loyalty points a customer earns for an order.
// The rules are in api/tests/ProductsApi.Tests/LoyaltyPointsTests.cs.
public static class LoyaltyPoints
{
    public static int Calculate(decimal orderTotal, CustomerTier tier)
    {
        // Free orders and refunds earn nothing - and never take points away.
        if (orderTotal <= 0)
        {
            return 0;
        }

        var pointsPerDollar = tier switch
        {
            CustomerTier.Gold => 2.0m,
            CustomerTier.Silver => 1.5m,
            _ => 1.0m,
        };

        // Partial points are always rounded down: 149.985 -> 149.
        return (int)Math.Floor(orderTotal * pointsPerDollar);
    }
}
