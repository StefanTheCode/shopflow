using System.Net;
using System.Net.Http.Json;
using ProductsApi.Contracts;

namespace ProductsApi.Tests;

// Acceptance criteria 1-4 from docs/specs/low-stock-alerts.md
public class LowStockEndpointsTests(ProductsApiFactory factory) : IClassFixture<ProductsApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task GetLowStock_DefaultThreshold_ReturnsProductsAtOrBelowFiveLowestFirst()
    {
        var products = await _client.GetFromJsonAsync<List<LowStockProductDto>>("/api/products/low-stock", TestContext.Current.CancellationToken);

        products.Should().Equal(
            new LowStockProductDto(11, "Coffee Grinder", "Home", 2),
            new LowStockProductDto(4, "USB-C Dock", "Electronics", 3),
            new LowStockProductDto(14, "Camping Stove", "Outdoor", 4));
    }

    [Fact]
    public async Task GetLowStock_StockEqualToThreshold_IsIncluded()
    {
        var products = await _client.GetFromJsonAsync<List<LowStockProductDto>>("/api/products/low-stock?threshold=3", TestContext.Current.CancellationToken);

        products!.Select(p => p.Name).Should().Equal("Coffee Grinder", "USB-C Dock");
    }

    [Fact]
    public async Task GetLowStock_NothingAtOrBelowThreshold_ReturnsEmptyList()
    {
        var response = await _client.GetAsync("/api/products/low-stock?threshold=1", TestContext.Current.CancellationToken);
        var products = await response.Content.ReadFromJsonAsync<List<LowStockProductDto>>(TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        products.Should().BeEmpty();
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1001)]
    public async Task GetLowStock_ThresholdOutOfRange_Returns400(int threshold)
    {
        var response = await _client.GetAsync($"/api/products/low-stock?threshold={threshold}", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
