using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using ProductsApi.Contracts;

namespace ProductsApi.Tests;

public class NewProductsEndpointsTests(ProductsApiFactory factory) : IClassFixture<ProductsApiFactory>
{
    // All seeded products were created on 15 Jan 2026, 09:00 UTC.
    private static readonly DateTimeOffset Now = new(2026, 2, 1, 12, 0, 0, TimeSpan.Zero);

    private HttpClient CreateClient() =>
        factory
            .WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
                services.AddSingleton<TimeProvider>(new FakeTimeProvider(Now))))
            .CreateClient();

    [Fact]
    public async Task GetNew_ProductsCreatedWithinDays_ReturnsThem()
    {
        var products = await CreateClient().GetFromJsonAsync<List<ProductDto>>("/api/products/new?days=30", TestContext.Current.CancellationToken);

        products.Should().HaveCount(16);
        products!.Select(p => p.Name).Should().Contain("Mechanical Keyboard");
    }

    [Fact]
    public async Task GetNew_ProductsOlderThanDays_ReturnsEmptyList()
    {
        var products = await CreateClient().GetFromJsonAsync<List<ProductDto>>("/api/products/new?days=7", TestContext.Current.CancellationToken);

        products.Should().BeEmpty();
    }

    [Fact]
    public async Task GetNew_DaysIsZero_Returns400()
    {
        var response = await CreateClient().GetAsync("/api/products/new?days=0", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
