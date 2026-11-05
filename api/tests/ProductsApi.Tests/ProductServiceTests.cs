using Moq;
using ProductsApi.Contracts;
using ProductsApi.Domain;
using ProductsApi.Repositories;
using ProductsApi.Services;

namespace ProductsApi.Tests;

public class ProductServiceTests
{
    private readonly Mock<IProductRepository> _products = new();
    private readonly Mock<ICategoryRepository> _categories = new();
    private readonly Mock<IPromotionRepository> _promotions = new();
    private readonly ProductService _sut;

    public ProductServiceTests()
    {
        _promotions
            .Setup(r => r.GetActiveAsync(It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        _sut = new ProductService(_products.Object, _categories.Object, _promotions.Object, TimeProvider.System);
    }

    [Fact]
    public async Task GetById_ProductExists_MapsToDto()
    {
        var product = new Product
        {
            Id = 5,
            Name = "Clean Code in C#",
            Price = 39.90m,
            Stock = 80,
            Category = new Category { Name = "Books" },
        };
        _products.Setup(r => r.GetByIdAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(product);

        var dto = await _sut.GetByIdAsync(5, CancellationToken.None);

        dto.Should().BeEquivalentTo(new ProductDto(5, "Clean Code in C#", "", 39.90m, 80, "Books"));
    }

    [Fact]
    public async Task GetById_ProductMissing_ReturnsNull()
    {
        _products.Setup(r => r.GetByIdAsync(42, It.IsAny<CancellationToken>())).ReturnsAsync((Product?)null);

        var dto = await _sut.GetByIdAsync(42, CancellationToken.None);

        dto.Should().BeNull();
    }

    [Fact]
    public async Task GetPage_ClampsPageSizeTo100()
    {
        _products
            .Setup(r => r.GetPageAsync(1, 100, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResult<ProductDto>([], 1, 100, 0));

        var page = await _sut.GetPageAsync(page: 0, pageSize: 5000, categoryId: null, CancellationToken.None);

        page.PageSize.Should().Be(100);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(366)]
    public async Task GetNew_DaysOutOfRange_ThrowsArgumentOutOfRange(int days)
    {
        var act = () => _sut.GetNewAsync(days, CancellationToken.None);

        await act.Should().ThrowAsync<ArgumentOutOfRangeException>();
    }
}
