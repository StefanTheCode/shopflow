using Microsoft.Extensions.AI;
using Moq;
using ProductsApi.Ai;
using ProductsApi.Domain;
using ProductsApi.Repositories;
using ProductsApi.Tests.Fakes;

namespace ProductsApi.Tests.Ai;

public class ProductCopywriterTests
{
    private readonly FakeChatClient _chat = new();
    private readonly Mock<IProductRepository> _products = new();
    private readonly ProductCopywriter _sut;

    public ProductCopywriterTests()
    {
        _sut = new ProductCopywriter(_chat, _products.Object);
        _products
            .Setup(r => r.GetByIdAsync(12, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Product
            {
                Id = 12,
                Name = "Trail Running Shoes",
                Description = "Waterproof trail shoes with aggressive grip.",
                Price = 139.00m,
                Category = new Category { Name = "Outdoor" },
            });
    }

    [Fact]
    public async Task Write_ParsesTheStructuredAnswer()
    {
        _chat.Reply("""{"headline":"Own the wet trail","description":"Waterproof and grippy.","tags":["trail","running","waterproof"]}""");

        var copy = await _sut.WriteAsync(12, TestContext.Current.CancellationToken);

        copy!.Headline.Should().Be("Own the wet trail");
        copy.Tags.Should().Equal("trail", "running", "waterproof");
    }

    [Fact]
    public async Task Write_AsksForAJsonSchemaAndSendsTheProductFacts()
    {
        _chat.Reply("""{"headline":"h","description":"d","tags":[]}""");

        await _sut.WriteAsync(12, TestContext.Current.CancellationToken);

        var format = _chat.RequestOptions[0]!.ResponseFormat.Should().BeOfType<ChatResponseFormatJson>().Subject;
        format.Schema.ToString().Should().Contain("headline").And.Contain("tags");
        var prompt = _chat.LastRequest.Last(m => m.Role == ChatRole.User).Text;
        prompt.Should().Contain("Trail Running Shoes").And.Contain("Price: $139.00").And.Contain("Category: Outdoor");
    }

    [Fact]
    public async Task Write_UnknownProduct_ReturnsNullWithoutCallingTheModel()
    {
        var copy = await _sut.WriteAsync(999, TestContext.Current.CancellationToken);

        copy.Should().BeNull();
        _chat.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Write_ModelReturnsGarbage_ThrowsInvalidOutput()
    {
        _chat.Reply("Sure! Here is some copy: Own the trail.");

        var act = () => _sut.WriteAsync(12, TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<AiInvalidOutputException>();
    }
}
