using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ProductsApi.Ai;
using ProductsApi.Domain;
using ProductsApi.Repositories;
using ProductsApi.Tests.Fakes;

namespace ProductsApi.Tests.Ai;

public class ProductEmbeddingsTests
{
    private readonly Mock<IProductRepository> _products = new();
    private readonly Product _shoes = new()
    {
        Id = 12,
        Name = "Trail Running Shoes",
        Description = "Waterproof trail shoes with aggressive grip.",
        Category = new Category { Name = "Outdoor" },
    };

    public ProductEmbeddingsTests()
    {
        _products.Setup(r => r.GetForEmbeddingAsync(false, It.IsAny<CancellationToken>())).ReturnsAsync([_shoes]);
    }

    [Fact]
    public void TextFor_CombinesNameCategoryAndDescription()
    {
        ProductEmbeddings.TextFor(_shoes).Should().Be("Trail Running Shoes. Outdoor. Waterproof trail shoes with aggressive grip.");
    }

    [Fact]
    public async Task Backfill_StoresAVectorAndSaves()
    {
        var sut = new ProductEmbeddings(new FakeEmbeddingGenerator(), _products.Object, NullLogger<ProductEmbeddings>.Instance);

        var count = await sut.BackfillAsync(force: false, TestContext.Current.CancellationToken);

        count.Should().Be(1);
        _shoes.Embedding!.ToArray().Should().HaveCount(1536);
        _products.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Backfill_ModelWithOtherDimensions_FailsWithAClearMessage()
    {
        // e.g. switching to Ollama's nomic-embed-text (768 dimensions) without changing the column
        var sut = new ProductEmbeddings(new FakeEmbeddingGenerator(dimensions: 768), _products.Object, NullLogger<ProductEmbeddings>.Instance);

        var act = () => sut.BackfillAsync(force: false, TestContext.Current.CancellationToken);

        (await act.Should().ThrowAsync<AiNotConfiguredException>()).WithMessage("*768 dimensions*vector(1536)*");
        _products.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
