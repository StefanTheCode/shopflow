using ProductsApi.Domain;
using ProductsApi.Legacy;

namespace ProductsApi.Tests;

// Characterization tests: they lock in what Legacy/PricingEngine.Calculate DOES today, not what it should do.
// Lines marked QUIRK are surprising behaviour we keep on purpose until the business decides otherwise.
// If one of these fails after a refactor, the refactor changed behaviour.
public class PricingEngineCharacterizationTests
{
    private static readonly DateTime RegularDay = new(2026, 3, 10, 12, 0, 0);

    private static readonly Category Electronics = new() { Id = 1, Name = "Electronics" };
    private static readonly Category Books = new() { Id = 2, Name = "Books" };
    private static readonly Category Home = new() { Id = 3, Name = "Home" };
    private static readonly Category Outdoor = new() { Id = 4, Name = "Outdoor" };

    private static Product ProductIn(Category category, decimal price) =>
        new() { Name = $"{category.Name} item", Price = price, CategoryId = category.Id, Category = category };

    private static decimal Calculate(Product product, CustomerTier tier = CustomerTier.Regular, string? coupon = null, int quantity = 1, DateTime? now = null) =>
        PricingEngine.Calculate(product, quantity, tier, coupon, now ?? RegularDay);

    // ---- gift cards and products without a category ----

    [Fact]
    public void GiftCard_IsNeverDiscounted()
    {
        var giftCard = new Product { Name = "Gift Card - $50", Price = 50.00m, CategoryId = null };

        Calculate(giftCard, CustomerTier.Gold, "VIP20", quantity: 60).Should().Be(50.00m);
    }

    [Fact]
    public void ProductWithoutCategory_NotNamedGiftCard_GetsTheDefaultRules()
    {
        // QUIRK: "gift card" is detected by CategoryId == null AND the name prefix, not by a flag.
        var product = new Product { Name = "Mystery Box", Price = 100.00m, CategoryId = null };

        Calculate(product, CustomerTier.Gold).Should().Be(90.00m);
    }

    [Fact]
    public void ProductWithoutCategoryAndName_IsNotAGiftCard()
    {
        var product = new Product { Name = null!, Price = 100.00m, CategoryId = null };

        Calculate(product).Should().Be(100.00m);
    }

    // ---- no discount ----

    [Fact]
    public void RegularCustomer_NoCoupon_PaysListPrice()
    {
        Calculate(ProductIn(Home, 45.00m)).Should().Be(45.00m);
    }

    [Fact]
    public void NoDateGiven_UsesTheServerClock()
    {
        // QUIRK: the default is DateTime.Now (server local time, not UTC, not TimeProvider).
        PricingEngine.Calculate(ProductIn(Home, 45.00m), 1, CustomerTier.Regular, couponCode: null).Should().Be(45.00m);
    }

    // ---- coupons ----

    [Fact]
    public void Welcome10_RegularCustomer_TakesTenPercentOffThePrice()
    {
        Calculate(ProductIn(Home, 45.00m), coupon: "WELCOME10").Should().Be(40.50m);
    }

    [Fact]
    public void Welcome10_IsCaseInsensitive()
    {
        Calculate(ProductIn(Home, 45.00m), coupon: "welcome10").Should().Be(40.50m);
    }

    [Fact]
    public void Welcome10_SilverCustomer_IsIgnored()
    {
        // Only the 5% Silver tier discount applies.
        Calculate(ProductIn(Home, 45.00m), CustomerTier.Silver, "WELCOME10").Should().Be(42.75m);
    }

    [Fact]
    public void Welcome10_IsAppliedBeforeQuantityBreaks()
    {
        // QUIRK: WELCOME10 lowers the price first, the quantity break is then taken from the lower price.
        Calculate(ProductIn(Home, 100.00m), coupon: "WELCOME10", quantity: 11).Should().Be(85.50m);
    }

    [Fact]
    public void Vip20_GoldCustomer_AddsTwentyPercentToTheTierDiscount()
    {
        Calculate(ProductIn(Home, 100.00m), CustomerTier.Gold, "VIP20").Should().Be(70.00m);
    }

    [Fact]
    public void Vip20_WithSpaces_StillWorks()
    {
        // QUIRK: only VIP20 is trimmed - " WELCOME10" would not work.
        Calculate(ProductIn(Home, 100.00m), CustomerTier.Gold, " vip20 ").Should().Be(70.00m);
    }

    [Fact]
    public void Vip20_NotGold_IsSilentlyIgnored()
    {
        // QUIRK: no error, the coupon just does nothing (ticket #311).
        Calculate(ProductIn(Home, 100.00m), CustomerTier.Silver, "VIP20").Should().Be(95.00m);
    }

    [Theory]
    [InlineData(27)]
    [InlineData(30)]
    public void BlackFriday_November27To30_TakesTwentyFivePercentOff(int day)
    {
        // QUIRK: the window is hard-coded to 27-30 November of ANY year.
        Calculate(ProductIn(Home, 100.00m), coupon: "BLACKFRIDAY", now: new DateTime(2026, 11, day)).Should().Be(75.00m);
    }

    [Theory]
    [InlineData(2026, 11, 26)]
    [InlineData(2026, 10, 28)]
    public void BlackFriday_OutsideTheWindow_IsIgnored(int year, int month, int day)
    {
        Calculate(ProductIn(Home, 100.00m), coupon: "BLACKFRIDAY", now: new DateTime(year, month, day)).Should().Be(100.00m);
    }

    [Theory]
    [InlineData(20)]
    [InlineData(60)]
    public void BlackFriday_DoesNotStackWithQuantityBreaks(int quantity)
    {
        Calculate(ProductIn(Home, 100.00m), coupon: "BLACKFRIDAY", quantity: quantity, now: new DateTime(2026, 11, 28)).Should().Be(75.00m);
    }

    [Fact]
    public void StaffCode_FourDigitNumber_TakesThirtyPercentOff()
    {
        Calculate(ProductIn(Home, 100.00m), coupon: "STAFF-1234").Should().Be(70.00m);
    }

    [Theory]
    [InlineData("STAFF-1000")]
    [InlineData("STAFF-9999")]
    [InlineData("STAFF-ABCD")]
    public void StaffCode_OutOfRangeOrNotANumber_IsIgnored(string coupon)
    {
        // QUIRK: the range check is exclusive, so 1000 and 9999 are not valid staff numbers.
        Calculate(ProductIn(Home, 100.00m), coupon: coupon).Should().Be(100.00m);
    }

    [Fact]
    public void UnknownCoupon_IsIgnored()
    {
        Calculate(ProductIn(Home, 100.00m), coupon: "SUMMER").Should().Be(100.00m);
    }

    // ---- tiers ----

    [Theory]
    [InlineData(CustomerTier.Gold, 93.00)]
    [InlineData(CustomerTier.Silver, 97.00)]
    public void TierDiscount_Electronics_IsSmaller(CustomerTier tier, decimal expected)
    {
        Calculate(ProductIn(Electronics, 100.00m), tier).Should().Be(expected);
    }

    [Theory]
    [InlineData(CustomerTier.Gold, 90.00)]
    [InlineData(CustomerTier.Silver, 95.00)]
    public void TierDiscount_OtherCategories(CustomerTier tier, decimal expected)
    {
        Calculate(ProductIn(Home, 100.00m), tier).Should().Be(expected);
    }

    // ---- quantity breaks ----

    [Theory]
    [InlineData(10, 100.00)]
    [InlineData(11, 95.00)]
    [InlineData(49, 95.00)]
    [InlineData(50, 92.00)]
    public void QuantityBreak_MoreThanTenItems(int quantity, decimal expected)
    {
        // QUIRK: the comment in the code says "10 or more", the code says "more than 10".
        Calculate(ProductIn(Home, 100.00m), quantity: quantity).Should().Be(expected);
    }

    // ---- category caps ----

    [Fact]
    public void ElectronicsCap_FifteenPercent()
    {
        // 7% Gold + 30% staff = 37% -> capped at 15%.
        Calculate(ProductIn(Electronics, 100.00m), CustomerTier.Gold, "STAFF-1234").Should().Be(85.00m);
    }

    [Fact]
    public void BooksCap_FivePercent()
    {
        // Fixed book price law: 10% Gold -> capped at 5%.
        Calculate(ProductIn(Books, 100.00m), CustomerTier.Gold).Should().Be(95.00m);
    }

    [Fact]
    public void BooksUnderTheCap_NoDiscount()
    {
        Calculate(ProductIn(Books, 39.90m)).Should().Be(39.90m);
    }

    [Fact]
    public void DefaultCap_FortyPercent()
    {
        // 10% Gold + 30% staff + 8% quantity = 48% -> capped at 40%.
        Calculate(ProductIn(Home, 100.00m), CustomerTier.Gold, "STAFF-1234", quantity: 50).Should().Be(60.00m);
    }

    // ---- final adjustments ----

    [Fact]
    public void MinimumPrice_IsOneDollar()
    {
        Calculate(ProductIn(Home, 1.10m), coupon: "STAFF-1234").Should().Be(1.00m);
    }

    [Fact]
    public void Outdoor_Over100_EndsIn99_EvenAboveTheListPrice()
    {
        // QUIRK: the .99 hack can RAISE the price: $139.00 becomes $139.99 for a regular customer.
        Calculate(ProductIn(Outdoor, 139.00m)).Should().Be(139.99m);
    }

    [Fact]
    public void Outdoor_Over100_WithDiscount_EndsIn99()
    {
        // 139.00 - 5% = 132.05 -> 132.99
        Calculate(ProductIn(Outdoor, 139.00m), CustomerTier.Silver).Should().Be(132.99m);
    }

    [Fact]
    public void Outdoor_100OrLess_KeepsItsPrice()
    {
        Calculate(ProductIn(Outdoor, 89.00m)).Should().Be(89.00m);
    }

    [Fact]
    public void Rounding_IsBankersRounding()
    {
        // QUIRK: Math.Round defaults to MidpointRounding.ToEven: 10.05 - 10% = 9.045 -> 9.04, not 9.05.
        Calculate(ProductIn(Home, 10.05m), CustomerTier.Gold).Should().Be(9.04m);
    }
}
