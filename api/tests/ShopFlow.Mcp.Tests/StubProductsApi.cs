using System.Net;
using System.Text;

namespace ShopFlow.Mcp.Tests;

// Pretends to be the ProductsApi: path-and-query -> (status, JSON body).
public sealed class StubProductsApi : HttpMessageHandler
{
    private readonly Dictionary<string, (HttpStatusCode Status, string Json)> _routes = [];

    public StubProductsApi On(string pathAndQuery, string json, HttpStatusCode status = HttpStatusCode.OK)
    {
        _routes[pathAndQuery] = (status, json);
        return this;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var (status, json) = _routes.TryGetValue(request.RequestUri!.PathAndQuery, out var route)
            ? route
            : (HttpStatusCode.NotFound, "{}");
        return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") });
    }

    public ShopFlowApiClient CreateClient() => new(new HttpClient(this) { BaseAddress = new Uri("http://api.test/") });
}
