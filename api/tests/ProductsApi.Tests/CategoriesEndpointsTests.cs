using System.Net;
using System.Net.Http.Json;
using ProductsApi.Contracts;

namespace ProductsApi.Tests;

public class CategoriesEndpointsTests(ProductsApiFactory factory) : IClassFixture<ProductsApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task GetProducts_ExistingCategory_ReturnsItsProductsByName()
    {
        var products = await _client.GetFromJsonAsync<List<ProductDto>>("/api/categories/4/products", TestContext.Current.CancellationToken);

        products!.Select(p => p.Name).Should().Equal(
            "Camping Stove", "Hiking Backpack 30L", "Insulated Bottle 1L", "Trail Running Shoes");
        products.Should().OnlyContain(p => p.CategoryName == "Outdoor" && p.CategoryId == 4);
    }

    [Fact]
    public async Task GetProducts_UnknownCategory_Returns404()
    {
        var response = await _client.GetAsync("/api/categories/999/products", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
