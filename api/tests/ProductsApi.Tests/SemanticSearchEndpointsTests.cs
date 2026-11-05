using System.Net;
using System.Net.Http.Json;
using ProductsApi.Contracts;

namespace ProductsApi.Tests;

// Real Postgres + pgvector, fake (deterministic) embeddings.
public class SemanticSearchEndpointsTests(ProductsApiFactory factory) : IClassFixture<ProductsApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Backfill_ThenSemanticSearch_FindsTheTrailShoesFirst()
    {
        var backfill = await _client.PostAsync("/api/ai/embeddings/backfill?force=true", null, TestContext.Current.CancellationToken);
        var result = await backfill.Content.ReadFromJsonAsync<EmbeddingBackfillResult>(TestContext.Current.CancellationToken);
        result!.Updated.Should().BeGreaterThanOrEqualTo(16);

        var hits = await _client.GetFromJsonAsync<List<ProductSearchResult>>(
            "/api/products/semantic-search?q=waterproof shoes for running in the rain&take=3", TestContext.Current.CancellationToken);

        hits.Should().HaveCount(3);
        hits![0].Product.Name.Should().Be("Trail Running Shoes");
        hits.Should().BeInDescendingOrder(h => h.Similarity);
    }

    [Fact]
    public async Task Backfill_SecondRun_OnlyEmbedsProductsWithoutAVector()
    {
        await _client.PostAsync("/api/ai/embeddings/backfill", null, TestContext.Current.CancellationToken);

        var again = await _client.PostAsync("/api/ai/embeddings/backfill", null, TestContext.Current.CancellationToken);
        var result = await again.Content.ReadFromJsonAsync<EmbeddingBackfillResult>(TestContext.Current.CancellationToken);

        result!.Updated.Should().Be(0);
    }

    [Fact]
    public async Task SemanticSearch_WithoutQuery_Returns400()
    {
        var response = await _client.GetAsync("/api/products/semantic-search", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
