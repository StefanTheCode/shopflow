using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProductsApi.Ai.Agents;
using ProductsApi.Data;
using ProductsApi.Domain;
using ProductsApi.Tests.Fakes;

namespace ProductsApi.Tests.Ai;

// The agent's tools are plain C# methods - test them like any other code (real Postgres, fixed clock).
public class SupportToolsTests(ProductsApiFactory factory) : IClassFixture<ProductsApiFactory>, IAsyncLifetime
{
    private AsyncServiceScope _scope;
    private AppDbContext _db = null!;

    public async ValueTask InitializeAsync()
    {
        _ = factory.CreateClient(); // migrate + seed
        _scope = factory.Services.CreateAsyncScope();
        _db = _scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await _db.ReturnRequests.ExecuteDeleteAsync();
    }

    public ValueTask DisposeAsync() => _scope.DisposeAsync();

    [Fact]
    public async Task GetProductStock_ReturnsTheStockLevel()
    {
        var result = await Tools(DateTime.UtcNow).GetProductStockAsync(4, TestContext.Current.CancellationToken);

        result.Should().Be("USB-C Dock (product 4): 3 in stock.");
    }

    [Fact]
    public async Task GetProductStock_UnknownProduct_SaysSo()
    {
        var result = await Tools(DateTime.UtcNow).GetProductStockAsync(999, TestContext.Current.CancellationToken);

        result.Should().Be("Product 999 does not exist.");
    }

    [Fact]
    public async Task GetOrderStatus_ReturnsLinesAndTheReturnWindow()
    {
        var order = await LatestOrder();

        var result = await Tools(order.CreatedAtUtc.AddDays(3)).GetOrderStatusAsync(order.Id, TestContext.Current.CancellationToken);

        var status = result.Should().BeOfType<OrderStatus>().Subject;
        status.Status.Should().Be("Shipped");
        status.CanBeReturned.Should().BeTrue();
        status.ReturnWindowEndsUtc.Should().Be(order.CreatedAtUtc.AddDays(30));
        status.Lines.Should().HaveCount(order.Lines.Count);
    }

    [Fact]
    public async Task CreateReturnRequest_RecentOrder_CreatesIt()
    {
        var order = await LatestOrder(o => !IsGiftCard(o.Lines[0].Product));
        var productId = order.Lines[0].ProductId;

        var result = await Tools(order.CreatedAtUtc.AddDays(10)).CreateReturnRequestAsync(order.Id, productId, "Too small", TestContext.Current.CancellationToken);

        result.Should().StartWith("Return request").And.Contain($"order {order.Id}");
        (await _db.ReturnRequests.SingleAsync(r => r.OrderId == order.Id, TestContext.Current.CancellationToken))
            .Should().Match<ReturnRequest>(r => r.ProductId == productId && r.Reason == "Too small");
    }

    [Fact]
    public async Task CreateReturnRequest_OrderOlderThan30Days_IsRefused()
    {
        var order = await LatestOrder(o => !IsGiftCard(o.Lines[0].Product));

        var result = await Tools(order.CreatedAtUtc.AddDays(31)).CreateReturnRequestAsync(order.Id, order.Lines[0].ProductId, "Late", TestContext.Current.CancellationToken);

        result.Should().Contain("older than 30 days").And.Contain("Nothing was created");
        (await _db.ReturnRequests.AnyAsync(TestContext.Current.CancellationToken)).Should().BeFalse();
    }

    [Fact]
    public async Task CreateReturnRequest_GiftCard_IsRefused()
    {
        var order = await LatestOrder(o => o.Lines.Any(l => IsGiftCard(l.Product)));

        var result = await Tools(order.CreatedAtUtc.AddDays(1)).CreateReturnRequestAsync(order.Id, 7, "Unwanted gift", TestContext.Current.CancellationToken);

        result.Should().StartWith("Gift cards are non-refundable");
    }

    [Fact]
    public async Task CreateReturnRequest_ProductNotOnTheOrder_IsRefused()
    {
        var order = await LatestOrder(o => o.Lines.All(l => l.ProductId != 16));

        var result = await Tools(order.CreatedAtUtc).CreateReturnRequestAsync(order.Id, 16, "x", TestContext.Current.CancellationToken);

        result.Should().Be($"Product 16 is not part of order {order.Id}. Nothing was created.");
    }

    private SupportTools Tools(DateTime utcNow) => new(_db, new FixedTimeProvider(utcNow));

    private static bool IsGiftCard(Product product) => product.Name.StartsWith("Gift Card");

    private async Task<Order> LatestOrder(Func<Order, bool>? where = null)
    {
        var recent = await _db.Orders.AsNoTracking()
            .Include(o => o.Lines).ThenInclude(l => l.Product)
            .OrderByDescending(o => o.CreatedAtUtc)
            .Take(200)
            .ToListAsync(TestContext.Current.CancellationToken);
        return recent.First(o => where?.Invoke(o) ?? true);
    }
}
