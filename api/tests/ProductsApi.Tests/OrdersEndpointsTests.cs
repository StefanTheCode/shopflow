using System.Net;
using System.Net.Http.Json;
using ProductsApi.Contracts;
using ProductsApi.Domain;

namespace ProductsApi.Tests;

public class OrdersEndpointsTests(ProductsApiFactory factory) : IClassFixture<ProductsApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Create_ValidOrder_CalculatesTotals()
    {
        var request = new CreateOrderRequest(
            "ana@example.com",
            CustomerTier.Regular,
            CouponCode: null,
            Lines: [new CreateOrderLine(ProductId: 10, Quantity: 1)]);

        var response = await _client.PostAsJsonAsync("/api/orders", request, TestContext.Current.CancellationToken);
        var order = await response.Content.ReadFromJsonAsync<OrderDto>(TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        order!.Subtotal.Should().Be(45.00m);
        order.ShippingCost.Should().Be(4.99m);
        order.Total.Should().Be(49.99m);
    }

    [Fact]
    public async Task Create_UnknownProduct_Returns400()
    {
        var request = new CreateOrderRequest(
            "ana@example.com",
            CustomerTier.Regular,
            CouponCode: null,
            Lines: [new CreateOrderLine(ProductId: 999, Quantity: 1)]);

        var response = await _client.PostAsJsonAsync("/api/orders", request, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Create_OrderWithoutLines_Returns400()
    {
        // logs/sample-error.log: an empty order reached CalculateShipping and crashed with a 500.
        var request = new CreateOrderRequest("ana@example.com", CustomerTier.Regular, CouponCode: null, Lines: []);

        var response = await _client.PostAsJsonAsync("/api/orders", request, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetAll_ReturnsSeededOrders()
    {
        var orders = await _client.GetFromJsonAsync<List<OrderDto>>("/api/orders", TestContext.Current.CancellationToken);

        orders.Should().HaveCountGreaterThanOrEqualTo(1000);
        orders!.Should().OnlyContain(o => o.Lines.Count > 0);
    }
}
