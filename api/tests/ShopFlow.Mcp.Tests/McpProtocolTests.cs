using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace ShopFlow.Mcp.Tests;

// What an MCP client really sends: one JSON-RPC POST to /mcp (stateless HTTP - no session, no initialize needed).
public class McpProtocolTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public McpProtocolTests(WebApplicationFactory<Program> factory)
    {
        var api = new StubProductsApi()
            .On("/api/products/7", """{"id":7,"name":"Gift Card - $50","description":"Digital gift card.","price":50.0,"stock":1000,"categoryName":null}""");

        _client = factory.WithWebHostBuilder(b => b.ConfigureTestServices(services =>
                services.AddHttpClient<ShopFlowApiClient>().ConfigurePrimaryHttpMessageHandler(() => api)))
            .CreateClient();
    }

    [Fact]
    public async Task ToolsList_ReturnsTheFourReadOnlyTools()
    {
        var result = await Rpc("tools/list", new { });

        var tools = result.GetProperty("tools").EnumerateArray().ToList();
        tools.Select(t => t.GetProperty("name").GetString())
            .Should().BeEquivalentTo("search_products", "get_product", "list_low_stock", "get_order_summary");
        tools.Should().OnlyContain(t => t.GetProperty("annotations").GetProperty("readOnlyHint").GetBoolean());
    }

    [Fact]
    public async Task ToolsCall_GetProduct_ReturnsTheProductAsText()
    {
        var result = await Rpc("tools/call", new { name = "get_product", arguments = new { productId = 7 } });

        result.TryGetProperty("isError", out var isError).Should().BeFalse(isError.ToString());
        result.GetProperty("content")[0].GetProperty("text").GetString().Should().Contain("Gift Card - $50");
    }

    [Fact]
    public async Task ToolsCall_UnknownProduct_IsAnErrorResultWithTheMessage()
    {
        var result = await Rpc("tools/call", new { name = "get_product", arguments = new { productId = 999 } });

        result.GetProperty("isError").GetBoolean().Should().BeTrue();
        result.GetProperty("content")[0].GetProperty("text").GetString().Should().Contain("Product 999 does not exist.");
    }

    private async Task<JsonElement> Rpc(string method, object parameters)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/mcp")
        {
            Content = new StringContent(JsonSerializer.Serialize(new { jsonrpc = "2.0", id = 1, method, @params = parameters }), Encoding.UTF8, "application/json"),
        };
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));

        using var response = await _client.SendAsync(request, TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();

        // Streamable HTTP answers as a server-sent event: "event: message" + "data: {json-rpc response}".
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        var json = body.Split('\n').Single(line => line.StartsWith("data: "))["data: ".Length..];
        return JsonDocument.Parse(json).RootElement.GetProperty("result");
    }
}
