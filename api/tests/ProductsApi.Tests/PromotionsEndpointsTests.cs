using System.Net;
using System.Net.Http.Json;
using ProductsApi.Contracts;

namespace ProductsApi.Tests;

public class PromotionsEndpointsTests(ProductsApiFactory factory) : IClassFixture<ProductsApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Create_ValidPromotion_Returns201WithCategoryName()
    {
        var request = new CreatePromotionRequest(CategoryId: 2, Percent: 20, new DateOnly(2027, 1, 1), new DateOnly(2027, 1, 31));

        var response = await _client.PostAsJsonAsync("/api/promotions", request, TestContext.Current.CancellationToken);
        var promotion = await response.Content.ReadFromJsonAsync<PromotionDto>(TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        promotion!.CategoryName.Should().Be("Books");
        promotion.Percent.Should().Be(20);
        promotion.ValidFrom.Should().Be(new DateOnly(2027, 1, 1));
        promotion.ValidTo.Should().Be(new DateOnly(2027, 1, 31));
    }

    [Fact]
    public async Task Create_OverlapsExistingPromotionForSameCategory_Returns400()
    {
        var first = new CreatePromotionRequest(CategoryId: 3, Percent: 10, new DateOnly(2027, 2, 1), new DateOnly(2027, 2, 14));
        var overlapping = new CreatePromotionRequest(CategoryId: 3, Percent: 15, new DateOnly(2027, 2, 14), new DateOnly(2027, 2, 28));
        (await _client.PostAsJsonAsync("/api/promotions", first, TestContext.Current.CancellationToken))
            .StatusCode.Should().Be(HttpStatusCode.Created);

        var response = await _client.PostAsJsonAsync("/api/promotions", overlapping, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(91)]
    public async Task Create_PercentOutsideOneToNinety_Returns400(int percent)
    {
        var request = new CreatePromotionRequest(CategoryId: 1, percent, new DateOnly(2027, 5, 1), new DateOnly(2027, 5, 31));

        var response = await _client.PostAsJsonAsync("/api/promotions", request, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Create_UnknownCategory_Returns400()
    {
        var request = new CreatePromotionRequest(CategoryId: 999, Percent: 20, new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 31));

        var response = await _client.PostAsJsonAsync("/api/promotions", request, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetAll_AfterCreate_ListsThePromotion()
    {
        var request = new CreatePromotionRequest(CategoryId: 4, Percent: 25, new DateOnly(2027, 4, 1), new DateOnly(2027, 4, 30));
        var created = await (await _client.PostAsJsonAsync("/api/promotions", request, TestContext.Current.CancellationToken))
            .Content.ReadFromJsonAsync<PromotionDto>(TestContext.Current.CancellationToken);

        var all = await _client.GetFromJsonAsync<List<PromotionDto>>("/api/promotions", TestContext.Current.CancellationToken);

        all.Should().ContainEquivalentOf(created);
    }
}
