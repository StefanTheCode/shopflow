using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using ProductsApi.Contracts;

namespace ProductsApi.Tests;

public class OrdersExportEndpointsTests(ProductsApiFactory factory) : IClassFixture<ProductsApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task ExportCsv_ReturnsCsvFileWithAllOrders()
    {
        var response = await _client.GetAsync("/api/orders/export.csv", TestContext.Current.CancellationToken);
        var lines = (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))
            .Split("\r\n", StringSplitOptions.RemoveEmptyEntries);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be("text/csv");
        response.Content.Headers.ContentDisposition!.FileName.Should().Be("orders.csv");
        lines[0].Should().Be("OrderId,CreatedAtUtc,CustomerEmail,Items,Subtotal,ShippingCost,Total");
        lines.Should().HaveCount(1001); // header + 1000 seeded orders
    }

    [Fact]
    public async Task ExportCsv_RowMatchesTheOrder()
    {
        var order = await _client.GetFromJsonAsync<OrderDto>("/api/orders/1", TestContext.Current.CancellationToken);

        var csv = await _client.GetStringAsync("/api/orders/export.csv", TestContext.Current.CancellationToken);

        var items = order!.Lines.Sum(l => l.Quantity);
        var expectedRow = string.Create(CultureInfo.InvariantCulture,
            $"1,2026-01-01T08:00:00Z,{order.CustomerEmail},{items},{order.Subtotal:0.00},{order.ShippingCost:0.00},{order.Total:0.00}");
        csv.Should().Contain($"\r\n{expectedRow}\r\n");
    }
}
