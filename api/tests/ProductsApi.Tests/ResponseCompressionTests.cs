using System.Net.Http.Headers;

namespace ProductsApi.Tests;

public class ResponseCompressionTests(ProductsApiFactory factory) : IClassFixture<ProductsApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Theory]
    [InlineData("br")]
    [InlineData("gzip")]
    public async Task GetOrders_ClientAcceptsCompression_ResponseIsCompressed(string encoding)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/orders");
        request.Headers.AcceptEncoding.Add(new StringWithQualityHeaderValue(encoding));

        using var response = await _client.SendAsync(request, TestContext.Current.CancellationToken);

        response.Content.Headers.ContentEncoding.Should().Equal(encoding);
    }

    [Fact]
    public async Task GetOrders_ClientSendsNoAcceptEncoding_ResponseIsNotCompressed()
    {
        using var response = await _client.GetAsync("/api/orders", TestContext.Current.CancellationToken);

        response.Content.Headers.ContentEncoding.Should().BeEmpty();
    }
}
