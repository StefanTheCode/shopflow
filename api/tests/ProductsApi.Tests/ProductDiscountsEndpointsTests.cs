using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using ProductsApi.Contracts;

namespace ProductsApi.Tests;

// Acceptance criterion 8 from docs/specs/category-promotions.md
public class ProductDiscountsEndpointsTests(ProductsApiFactory factory) : IClassFixture<ProductsApiFactory>
{
    private static readonly DateTimeOffset Now = new(2026, 3, 10, 12, 0, 0, TimeSpan.Zero);

    private readonly HttpClient _client = factory
        .WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddSingleton<TimeProvider>(new FakeTimeProvider(Now))))
        .CreateClient();

    private async Task CreatePromotionAsync(int categoryId, int percent, DateOnly validFrom, DateOnly validTo)
    {
        var request = new CreatePromotionRequest(categoryId, percent, validFrom, validTo);
        var response = await _client.PostAsJsonAsync("/api/promotions", request, TestContext.Current.CancellationToken);
        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task GetPage_CategoryWithActivePromotion_ReturnsDiscountedPrices()
    {
        await CreatePromotionAsync(categoryId: 2, percent: 20, new DateOnly(2026, 3, 1), new DateOnly(2026, 3, 31));

        var page = await _client.GetFromJsonAsync<PagedResult<ProductDto>>("/api/products?categoryId=2", TestContext.Current.CancellationToken);

        page!.Items.Single(p => p.Name == "Clean Code in C#").DiscountedPrice.Should().Be(31.92m);
        page.Items.Single(p => p.Name == "Designing Data-Intensive Apps").DiscountedPrice.Should().Be(43.20m);
    }

    [Fact]
    public async Task GetById_ProductWithActivePromotion_ReturnsDiscountedPrice()
    {
        await CreatePromotionAsync(categoryId: 4, percent: 10, new DateOnly(2026, 3, 1), new DateOnly(2026, 3, 31));

        var product = await _client.GetFromJsonAsync<ProductDto>("/api/products/12", TestContext.Current.CancellationToken);

        product!.Price.Should().Be(139.00m);
        product.DiscountedPrice.Should().Be(125.10m);
    }

    [Fact]
    public async Task GetById_PromotionNotStartedYet_ReturnsNullDiscountedPrice()
    {
        await CreatePromotionAsync(categoryId: 3, percent: 15, new DateOnly(2026, 4, 1), new DateOnly(2026, 4, 30));

        var product = await _client.GetFromJsonAsync<ProductDto>("/api/products/10", TestContext.Current.CancellationToken);

        product!.DiscountedPrice.Should().BeNull();
    }

    [Fact]
    public async Task GetById_GiftCardWithoutCategory_ReturnsNullDiscountedPrice()
    {
        var product = await _client.GetFromJsonAsync<ProductDto>("/api/products/7", TestContext.Current.CancellationToken);

        product!.CategoryId.Should().BeNull();
        product.DiscountedPrice.Should().BeNull();
    }
}
