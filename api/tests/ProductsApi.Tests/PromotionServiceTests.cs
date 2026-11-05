using Moq;
using ProductsApi.Contracts;
using ProductsApi.Domain;
using ProductsApi.Repositories;
using ProductsApi.Services;

namespace ProductsApi.Tests;

public class PromotionServiceTests
{
    private readonly Mock<IPromotionRepository> _promotions = new();
    private readonly Mock<ICategoryRepository> _categories = new();
    private readonly PromotionService _sut;

    public PromotionServiceTests()
    {
        _sut = new PromotionService(_promotions.Object, _categories.Object);
    }

    [Fact]
    public async Task Create_ValidRequest_SavesPromotionAndReturnsIt()
    {
        var validFrom = new DateOnly(2026, 11, 16);
        var validTo = new DateOnly(2026, 11, 22);
        Promotion? added = null;
        _categories.Setup(c => c.ExistsAsync(2, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _promotions
            .Setup(r => r.AddAsync(It.IsAny<Promotion>(), It.IsAny<CancellationToken>()))
            .Callback((Promotion promotion, CancellationToken _) => added = promotion);
        _promotions
            .Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Callback(() => added!.Id = 7); // the database assigns the id on save
        _promotions
            .Setup(r => r.GetByIdAsync(7, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PromotionDto(7, 2, "Books", 20, validFrom, validTo));

        var result = await _sut.CreateAsync(new CreatePromotionRequest(2, 20, validFrom, validTo), CancellationToken.None);

        added.Should().BeEquivalentTo(new { CategoryId = 2, Percent = 20, ValidFrom = validFrom, ValidTo = validTo });
        result.Should().Be(new PromotionDto(7, 2, "Books", 20, validFrom, validTo));
    }

    [Fact]
    public async Task Create_ValidToBeforeValidFrom_ThrowsArgumentException()
    {
        var request = new CreatePromotionRequest(2, 20, new DateOnly(2026, 11, 22), new DateOnly(2026, 11, 16));

        var act = () => _sut.CreateAsync(request, CancellationToken.None);

        await act.Should().ThrowAsync<ArgumentException>().WithMessage("validTo must be on or after validFrom.*");
    }

    [Fact]
    public async Task Create_OverlappingPromotion_ThrowsArgumentException()
    {
        _categories.Setup(c => c.ExistsAsync(2, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _promotions
            .Setup(r => r.HasOverlapAsync(2, It.IsAny<DateOnly>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        var request = new CreatePromotionRequest(2, 20, new DateOnly(2026, 11, 16), new DateOnly(2026, 11, 22));

        var act = () => _sut.CreateAsync(request, CancellationToken.None);

        await act.Should().ThrowAsync<ArgumentException>().WithMessage("Category 2 already has a promotion*");
    }
}
