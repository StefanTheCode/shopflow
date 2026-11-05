using ProductsApi.Domain;

namespace ProductsApi.Tests;

// Spec for loyalty points, agreed with marketing. Implementation pending in Domain/LoyaltyPoints.cs.
public class LoyaltyPointsTests
{
    [Fact]
    public void Calculate_RegularCustomer_EarnsOnePointPerDollar()
    {
        LoyaltyPoints.Calculate(120.00m, CustomerTier.Regular).Should().Be(120);
    }

    [Fact]
    public void Calculate_SilverCustomer_EarnsOneAndAHalfPointsPerDollar()
    {
        LoyaltyPoints.Calculate(100.00m, CustomerTier.Silver).Should().Be(150);
    }

    [Fact]
    public void Calculate_GoldCustomer_EarnsTwoPointsPerDollar()
    {
        LoyaltyPoints.Calculate(100.00m, CustomerTier.Gold).Should().Be(200);
    }

    [Fact]
    public void Calculate_FractionalPoints_AreAlwaysRoundedDown()
    {
        LoyaltyPoints.Calculate(99.99m, CustomerTier.Silver).Should().Be(149); // 149.985
        LoyaltyPoints.Calculate(10.99m, CustomerTier.Regular).Should().Be(10);
        LoyaltyPoints.Calculate(0.99m, CustomerTier.Gold).Should().Be(1); // 1.98
    }

    [Fact]
    public void Calculate_ZeroOrNegativeTotal_EarnsNoPoints()
    {
        LoyaltyPoints.Calculate(0m, CustomerTier.Gold).Should().Be(0);
        LoyaltyPoints.Calculate(-50.00m, CustomerTier.Regular).Should().Be(0); // refunds never take points away here
    }
}
