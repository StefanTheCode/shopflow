using Microsoft.Extensions.DependencyInjection;
using ProductsApi.Ai.Support;

namespace ProductsApi.Tests.Ai;

// A tiny eval set for retrieval: for each question we know which document MUST be retrieved.
// If a chunking or prompt change breaks one of these, the build goes red - before a customer notices.
// With fake embeddings this checks the pipeline; run the same set against the real model before a release.
public class RetrievalEvalTests(ProductsApiFactory factory) : IClassFixture<ProductsApiFactory>, IAsyncLifetime
{
    public async ValueTask InitializeAsync()
    {
        var response = await factory.CreateClient().PostAsync("/api/support/ingest", null);
        response.EnsureSuccessStatusCode();
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Theory]
    [InlineData("Is there a restocking fee for opened headphones?", "returns.md", "Opened electronics")]
    [InlineData("How much is shipping when my order is under $100?", "shipping.md", "Shipping fees")]
    [InlineData("How many years of warranty does the standing desk have?", "warranty.md", "Warranty periods")]
    [InlineData("Do gift cards expire?", "gift-cards.md", "Expiry")]
    public async Task TopResult_IsTheExpectedSection(string question, string document, string section)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<PolicyStore>();

        var results = await store.SearchAsync(question, take: 4, TestContext.Current.CancellationToken);

        results[0].Document.Should().Be(document);
        results[0].Section.Should().EndWith(section);
    }
}
