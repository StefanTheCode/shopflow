using ProductsApi.Domain;

namespace ProductsApi.Tests;

// Acceptance criteria 1-5 from docs/specs/category-promotions.md
public class PromotionTests
{
    private static readonly DateOnly Today = new(2026, 11, 20);

    private static Promotion BooksPromotion(int percent) => new()
    {
        CategoryId = 2,
        Percent = percent,
        ValidFrom = new DateOnly(2026, 11, 16),
        ValidTo = new DateOnly(2026, 11, 22),
    };

    [Fact]
    public void ApplyTo_TwentyPercent_ReducesThePrice()
    {
        var price = BooksPromotion(20).ApplyTo(39.90m);

        price.Should().Be(31.92m);
    }

    [Fact]
    public void ApplyTo_MidpointCents_RoundsHalfAwayFromZero()
    {
        // 12.45 * 0.9 = 11.205 -> 11.21 (banker's rounding would give 11.20)
        var price = BooksPromotion(10).ApplyTo(12.45m);

        price.Should().Be(11.21m);
    }

    [Fact]
    public void ApplyTo_DiscountBelowOneDollar_StopsAtOneDollar()
    {
        var price = BooksPromotion(90).ApplyTo(2.00m);

        price.Should().Be(1.00m);
    }

    [Fact]
    public void ApplyTo_PriceAlreadyBelowOneDollar_KeepsThePrice()
    {
        var price = BooksPromotion(50).ApplyTo(0.80m);

        price.Should().Be(0.80m);
    }

    [Fact]
    public void AppliesTo_ProductWithoutCategory_ReturnsFalse()
    {
        BooksPromotion(20).AppliesTo(categoryId: null, Today).Should().BeFalse();
    }

    [Fact]
    public void AppliesTo_ProductInAnotherCategory_ReturnsFalse()
    {
        BooksPromotion(20).AppliesTo(categoryId: 1, Today).Should().BeFalse();
    }

    [Theory]
    [InlineData("2026-11-16", true)]
    [InlineData("2026-11-22", true)]
    [InlineData("2026-11-15", false)]
    [InlineData("2026-11-23", false)]
    public void AppliesTo_ValidityWindow_IncludesFirstAndLastDay(string date, bool expected)
    {
        BooksPromotion(20).AppliesTo(categoryId: 2, DateOnly.Parse(date)).Should().Be(expected);
    }
}
