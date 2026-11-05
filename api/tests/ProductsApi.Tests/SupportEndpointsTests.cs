using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using ProductsApi.Contracts;
using ProductsApi.Data;

namespace ProductsApi.Tests;

// RAG end to end: real Postgres + pgvector, fake embeddings, scripted fake chat model.
public class SupportEndpointsTests(ProductsApiFactory factory) : IClassFixture<ProductsApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Ingest_ChunksAndStoresAllPolicyDocuments()
    {
        var result = await Ingest();

        result.Documents.Should().Be(4);
        result.Chunks.Should().BeGreaterThan(10);
    }

    [Fact]
    public async Task Ask_SendsNumberedSourcesAndReturnsTheCitedOnes()
    {
        await Ingest();
        factory.ChatClient.Reply("""{"answer":"Opened electronics have a 15% restocking fee [1].","sources":[1]}""");

        var answer = await Ask("Is there a restocking fee for opened headphones?");

        answer.Answer.Should().Contain("15% restocking fee");
        answer.Sources.Should().ContainSingle()
            .Which.Should().Match<SupportSource>(s => s.Number == 1 && s.Document == "returns.md" && s.Section.EndsWith("Opened electronics"));

        var prompt = factory.ChatClient.LastRequest;
        prompt[0].Text.Should().Contain("ONLY the numbered sources").And.Contain("I don't know based on our policies.");
        prompt[1].Text.Should().Contain("<source id=\"1\" document=\"returns.md\"").And.EndWith("Question: Is there a restocking fee for opened headphones?");
    }

    [Fact]
    public async Task Ask_ModelDoesNotKnow_ReturnsNoSources()
    {
        await Ingest();
        factory.ChatClient.Reply("""{"answer":"I don't know based on our policies.","sources":[]}""");

        var answer = await Ask("Do you sell gaming laptops?");

        answer.Answer.Should().Be("I don't know based on our policies.");
        answer.Sources.Should().BeEmpty();
    }

    [Fact]
    public async Task Ask_DropsCitationsOfSourcesThatWereNeverSent()
    {
        await Ingest();
        factory.ChatClient.Reply("""{"answer":"Gift cards never expire [2][9].","sources":[2,9]}""");

        var answer = await Ask("Do gift cards expire?");

        answer.Sources.Select(s => s.Number).Should().Equal(2);
    }

    [Fact]
    public async Task Ask_BeforeIngest_Returns503()
    {
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<AppDbContext>().PolicyChunks
                .ExecuteDeleteAsync(TestContext.Current.CancellationToken);
        }

        var response = await _client.PostAsJsonAsync("/api/support/ask", new AskRequest("Do gift cards expire?"), TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
    }

    [Fact]
    public async Task Ask_EmptyQuestion_Returns400()
    {
        var response = await _client.PostAsJsonAsync("/api/support/ask", new AskRequest(""), TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    private async Task<PolicyIngestResult> Ingest()
    {
        var response = await _client.PostAsync("/api/support/ingest", null, TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<PolicyIngestResult>(TestContext.Current.CancellationToken))!;
    }

    private async Task<SupportAnswer> Ask(string question)
    {
        var response = await _client.PostAsJsonAsync("/api/support/ask", new AskRequest(question), TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<SupportAnswer>(TestContext.Current.CancellationToken))!;
    }
}
