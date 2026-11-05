using System.Net;
using ModelContextProtocol;

namespace ShopFlow.Mcp.Tests;

public class ShopFlowToolsTests
{
    private const string Shoes = """{"id":12,"name":"Trail Running Shoes","description":"Waterproof trail shoes with aggressive grip.","price":139.0,"stock":22,"categoryName":"Outdoor"}""";
    private const string Lamp = """{"id":10,"name":"Desk Lamp","description":"LED lamp with adjustable color temperature.","price":45.0,"stock":54,"categoryName":"Home"}""";

    private readonly StubProductsApi _api = new();

    [Fact]
    public async Task SearchProducts_UsesTheApisSemanticSearch()
    {
        _api.On("/api/products/semantic-search?q=running%20in%20the%20rain&take=3", $$"""[{"product":{{Shoes}},"similarity":0.61}]""");

        var results = await Tools().SearchProducts("running in the rain", take: 3, TestContext.Current.CancellationToken);

        results.Should().ContainSingle().Which.Should().Be(new ProductSummary(12, "Trail Running Shoes", "Outdoor", 139.0m, 22, 0.61));
    }

    [Fact]
    public async Task SearchProducts_ApiWithoutAi_FallsBackToKeywords()
    {
        _api.On("/api/products/semantic-search?q=waterproof%20shoes&take=5", "{}", HttpStatusCode.ServiceUnavailable)
            .On("/api/products?page=1&pageSize=100", $$"""{"items":[{{Shoes}},{{Lamp}}],"totalCount":2}""");

        var results = await Tools().SearchProducts("waterproof shoes", ct: TestContext.Current.CancellationToken);

        results.Select(r => r.Name).Should().Equal("Trail Running Shoes");
        results[0].Similarity.Should().BeNull();
    }

    [Fact]
    public async Task GetProduct_Unknown_ThrowsAnMcpErrorTheClientCanRead()
    {
        var act = () => Tools().GetProduct(999, TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<McpException>().WithMessage("Product 999 does not exist.");
    }

    [Fact]
    public async Task GetOrderSummary_LeavesOutTheCustomerEmail()
    {
        _api.On("/api/orders/1000", """
            {"id":1000,"customerEmail":"secret@example.com","createdAtUtc":"2026-10-19T17:00:00Z","subtotal":129.0,"shippingCost":0,"total":129.0,
             "lines":[{"productId":1,"productName":"Mechanical Keyboard","quantity":1,"unitPrice":129.0,"lineTotal":129.0}]}
            """);

        var summary = await Tools().GetOrderSummary(1000, TestContext.Current.CancellationToken);

        summary.Items.Should().Be(1);
        summary.Lines.Should().ContainSingle().Which.Product.Should().Be("Mechanical Keyboard");
        System.Text.Json.JsonSerializer.Serialize(summary).Should().NotContain("secret@example.com");
    }

    [Fact]
    public async Task ListLowStock_RejectsAnInvalidThreshold()
    {
        var act = () => Tools().ListLowStock(-1, TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<McpException>();
    }

    private ShopFlowTools Tools() => new(_api.CreateClient());
}
