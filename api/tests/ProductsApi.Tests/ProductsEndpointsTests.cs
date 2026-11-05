using System.Net;
using System.Net.Http.Json;
using ProductsApi.Contracts;

namespace ProductsApi.Tests;

public class ProductsEndpointsTests(ProductsApiFactory factory) : IClassFixture<ProductsApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task GetPage_ReturnsFirstPageOfProducts()
    {
        var page = await _client.GetFromJsonAsync<PagedResult<ProductDto>>("/api/products?page=1&pageSize=5", TestContext.Current.CancellationToken);

        page!.Items.Should().HaveCount(5);
        page.TotalCount.Should().BeGreaterThan(5);
    }

    [Fact]
    public async Task GetById_ExistingProduct_ReturnsProductWithCategory()
    {
        var product = await _client.GetFromJsonAsync<ProductDto>("/api/products/1", TestContext.Current.CancellationToken);

        product!.Name.Should().Be("Mechanical Keyboard");
        product.CategoryName.Should().Be("Electronics");
    }

    [Fact]
    public async Task GetById_ProductWithoutCategory_ReturnsNullCategoryName()
    {
        // Product 7 (Gift Card) has no category - this used to throw a NullReferenceException.
        var response = await _client.GetAsync("/api/products/7", TestContext.Current.CancellationToken);
        var product = await response.Content.ReadFromJsonAsync<ProductDto>(TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        product!.Name.Should().Be("Gift Card - $50");
        product.CategoryName.Should().BeNull();
    }

    [Fact]
    public async Task GetById_UnknownProduct_Returns404()
    {
        var response = await _client.GetAsync("/api/products/9999", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Count_ReturnsNumberOfProducts()
    {
        var count = await _client.GetFromJsonAsync<int>("/api/products/count", TestContext.Current.CancellationToken);

        count.Should().BeGreaterThanOrEqualTo(16);
    }

    [Fact]
    public async Task Create_ValidProduct_Returns201()
    {
        var request = new CreateProductRequest("Laptop Stand", "Aluminium stand", 49.00m, 10, 1.2m, CategoryId: 1);

        var response = await _client.PostAsJsonAsync("/api/products", request, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Create_UnknownCategory_Returns400()
    {
        var request = new CreateProductRequest("Mystery Box", "", 10.00m, 1, 0.5m, CategoryId: 999);

        var response = await _client.PostAsJsonAsync("/api/products", request, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetLowStock_ReturnsProductsAtOrBelowTheThreshold_LowestFirst()
    {
        var products = await _client.GetFromJsonAsync<List<ProductDto>>("/api/products/low-stock?threshold=5", TestContext.Current.CancellationToken);

        products!.Select(p => p.Name).Should().Equal("Coffee Grinder", "USB-C Dock", "Camping Stove");
    }

    [Fact]
    public async Task GetLowStock_NegativeThreshold_Returns400()
    {
        var response = await _client.GetAsync("/api/products/low-stock?threshold=-1", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
