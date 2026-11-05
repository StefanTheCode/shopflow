namespace ProductsApi.Domain;

// Loyalty points a customer earns for an order.
// The rules are in api/tests/ProductsApi.Tests/LoyaltyPointsTests.cs.
public static class LoyaltyPoints
{
    public static int Calculate(decimal orderTotal, CustomerTier tier)
    {
        throw new NotImplementedException();
    }
}
