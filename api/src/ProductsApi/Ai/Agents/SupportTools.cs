using System.ComponentModel;
using Microsoft.EntityFrameworkCore;
using ProductsApi.Data;
using ProductsApi.Domain;

namespace ProductsApi.Ai.Agents;

public record OrderStatus(
    int OrderId,
    string Status,
    DateTime OrderedAtUtc,
    decimal Total,
    IReadOnlyList<OrderStatusLine> Lines,
    bool CanBeReturned,
    DateTime ReturnWindowEndsUtc);

public record OrderStatusLine(int ProductId, string ProductName, int Quantity);

// B4: the agent's tools. Plain C# methods - [Description] is what the model reads to decide when to call them.
// Business rules (30-day window, no gift cards) live HERE, in code, not in the prompt.
public sealed class SupportTools(AppDbContext db, TimeProvider time)
{
    public const int ReturnWindowDays = 30;

    [Description("Gets the current stock level of a product.")]
    public async Task<string> GetProductStockAsync(
        [Description("The product id, for example 4")] int productId, CancellationToken ct)
    {
        var product = await db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == productId, ct);
        return product is null
            ? $"Product {productId} does not exist."
            : $"{product.Name} (product {product.Id}): {product.Stock} in stock.";
    }

    [Description("Gets an order: status, date, total, products and whether it can still be returned.")]
    public async Task<object> GetOrderStatusAsync([Description("The order number")] int orderId, CancellationToken ct)
    {
        var order = await LoadOrderAsync(orderId, ct);
        if (order is null)
        {
            return $"Order {orderId} does not exist.";
        }

        var now = time.GetUtcNow().UtcDateTime;
        var returnWindowEnds = order.CreatedAtUtc.AddDays(ReturnWindowDays);

        return new OrderStatus(
            order.Id,
            StatusOf(order, now),
            order.CreatedAtUtc,
            order.Total,
            [.. order.Lines.Select(l => new OrderStatusLine(l.ProductId, l.Product.Name, l.Quantity))],
            now <= returnWindowEnds,
            returnWindowEnds);
    }

    [Description("Creates a return request for one product of an order. Needs approval by a human before it runs.")]
    public async Task<string> CreateReturnRequestAsync(
        [Description("The order number")] int orderId,
        [Description("The id of the product to return")] int productId,
        [Description("Why the customer returns the product")] string reason,
        CancellationToken ct)
    {
        var order = await LoadOrderAsync(orderId, ct);
        var line = order?.Lines.FirstOrDefault(l => l.ProductId == productId);
        var now = time.GetUtcNow().UtcDateTime;

        if (order is null || line is null)
        {
            return $"Product {productId} is not part of order {orderId}. Nothing was created.";
        }

        if (line.Product.Name.StartsWith("Gift Card", StringComparison.OrdinalIgnoreCase))
        {
            return "Gift cards are non-refundable and cannot be returned. Nothing was created.";
        }

        if (now > order.CreatedAtUtc.AddDays(ReturnWindowDays))
        {
            return $"Order {orderId} is older than {ReturnWindowDays} days, so it can't be returned. Defects are covered by the warranty. Nothing was created.";
        }

        if (await db.ReturnRequests.AnyAsync(r => r.OrderId == orderId && r.ProductId == productId, ct))
        {
            return $"A return request for product {productId} of order {orderId} already exists.";
        }

        var request = new ReturnRequest
        {
            OrderId = orderId,
            ProductId = productId,
            Quantity = line.Quantity,
            Reason = reason.Trim(),
            CreatedAtUtc = now,
        };
        db.ReturnRequests.Add(request);
        await db.SaveChangesAsync(ct);

        return $"Return request {request.Id} created for {line.Product.Name} (order {orderId}). The return label arrives by email within one business day.";
    }

    private Task<Order?> LoadOrderAsync(int orderId, CancellationToken ct) =>
        db.Orders
            .AsNoTracking()
            .Include(o => o.Lines).ThenInclude(l => l.Product)
            .FirstOrDefaultAsync(o => o.Id == orderId, ct);

    // ShopFlow has no carrier integration - the status is derived from the order age.
    private static string StatusOf(Order order, DateTime now) => (now - order.CreatedAtUtc).TotalDays switch
    {
        < 1 => "Processing",
        < 5 => "Shipped",
        _ => "Delivered",
    };
}
