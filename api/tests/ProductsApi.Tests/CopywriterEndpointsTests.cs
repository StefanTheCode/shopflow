using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using ProductsApi.Contracts;

namespace ProductsApi.Tests;

public class CopywriterEndpointsTests(ProductsApiFactory factory) : IClassFixture<ProductsApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task GenerateCopy_ReturnsTheModelsStructuredAnswer()
    {
        factory.ChatClient.Reply("""{"headline":"Rain? Good.","description":"Waterproof trail shoes.","tags":["trail","waterproof","running"]}""");

        var response = await _client.PostAsync("/api/ai/products/12/copy", null, TestContext.Current.CancellationToken);
        var copy = await response.Content.ReadFromJsonAsync<ProductCopy>(TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        copy!.Headline.Should().Be("Rain? Good.");
        copy.Tags.Should().Contain("waterproof");
    }

    [Fact]
    public async Task GenerateCopy_UnknownProduct_Returns404()
    {
        var response = await _client.PostAsync("/api/ai/products/9999/copy", null, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GenerateCopy_NoApiKey_Returns503WithAHelpfulMessage()
    {
        // The real OpenAI registration (no fake), and no key anywhere.
        await using var noKey = new ProductsApiFactory { UseFakeAi = false };
        await noKey.InitializeAsync();
        var client = noKey.WithWebHostBuilder(b => b
                .UseSetting("Ai:Provider", "OpenAI")
                .UseSetting("Ai:OpenAI:ApiKey", "")
                .UseSetting("OPENAI_API_KEY", ""))
            .CreateClient();

        var response = await client.PostAsync("/api/ai/products/12/copy", null, TestContext.Current.CancellationToken);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        problem!.Detail.Should().Contain("OPENAI_API_KEY");
    }
}
