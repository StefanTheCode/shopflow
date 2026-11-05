using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Hosting;

namespace ProductsApi.Tests;

public class RateLimitingTests(ProductsApiFactory factory) : IClassFixture<ProductsApiFactory>
{
    [Fact]
    public async Task AiEndpoints_Return429WithRetryAfter_WhenTheLimitIsUsedUp()
    {
        var client = factory.WithWebHostBuilder(b => b.UseSetting("Ai:RateLimit:PermitLimit", "2")).CreateClient();
        var ct = TestContext.Current.CancellationToken;

        (await client.GetAsync("/api/products/semantic-search?q=desk", ct)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await client.GetAsync("/api/products/semantic-search?q=desk", ct)).StatusCode.Should().Be(HttpStatusCode.OK);
        var third = await client.GetAsync("/api/products/semantic-search?q=desk", ct);

        third.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        third.Headers.RetryAfter.Should().NotBeNull();
        (await third.Content.ReadFromJsonAsync<ProblemDetails>(ct))!.Detail.Should().StartWith("Try again in");
    }

    [Fact]
    public async Task OtherEndpoints_AreNotLimited()
    {
        var client = factory.WithWebHostBuilder(b => b.UseSetting("Ai:RateLimit:PermitLimit", "1")).CreateClient();

        for (var i = 0; i < 5; i++)
        {
            (await client.GetAsync("/api/products/count", TestContext.Current.CancellationToken)).StatusCode.Should().Be(HttpStatusCode.OK);
        }
    }
}
