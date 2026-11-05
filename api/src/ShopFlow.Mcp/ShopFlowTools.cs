using System.ComponentModel;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace ShopFlow.Mcp;

public record ProductSummary(int Id, string Name, string? Category, decimal Price, int Stock, double? Similarity = null)
{
    public static ProductSummary From(ApiProduct p, double? similarity = null) =>
        new(p.Id, p.Name, p.CategoryName, p.Price, p.Stock, similarity);
}

public record OrderSummary(
    int OrderId,
    DateTime OrderedAtUtc,
    int Items,
    decimal Subtotal,
    decimal Shipping,
    decimal Total,
    IReadOnlyList<OrderSummaryLine> Lines);

public record OrderSummaryLine(int ProductId, string Product, int Quantity, decimal LineTotal);

// B5: four read-only tools any MCP client (Claude Code, Copilot, Codex...) can call.
// The descriptions are the prompt: they tell the model WHEN to use each tool.
[McpServerToolType]
public sealed class ShopFlowTools(ShopFlowApiClient api)
{
    [McpServerTool(Name = "search_products", ReadOnly = true)]
    [Description("Finds ShopFlow products by meaning (semantic search), e.g. 'something for running in the rain'.")]
    public async Task<IReadOnlyList<ProductSummary>> SearchProducts(
        [Description("What the user is looking for, in natural language")] string query,
        [Description("Maximum number of results, 1-20")] int take = 5,
        CancellationToken ct = default)
    {
        take = Math.Clamp(take, 1, 20);

        var hits = await api.SemanticSearchAsync(query, take, ct);
        if (hits is not null)
        {
            return [.. hits.Select(h => ProductSummary.From(h.Product, h.Similarity))];
        }

        // The API has no AI provider configured: fall back to a keyword match so the tool still works.
        var words = query.Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(w => w.Length >= 3).ToList();
        var products = await api.GetProductsAsync(ct);
        return
        [
            .. products
                .Where(p => words.Any(w => $"{p.Name} {p.Description}".Contains(w, StringComparison.OrdinalIgnoreCase)))
                .Take(take)
                .Select(p => ProductSummary.From(p)),
        ];
    }

    [McpServerTool(Name = "get_product", ReadOnly = true)]
    [Description("Gets one product by id: name, description, category, price and stock.")]
    public async Task<ApiProduct> GetProduct([Description("The product id")] int productId, CancellationToken ct = default) =>
        await api.GetProductAsync(productId, ct) ?? throw new McpException($"Product {productId} does not exist.");

    [McpServerTool(Name = "list_low_stock", ReadOnly = true)]
    [Description("Lists products whose stock is at or below a threshold, lowest stock first.")]
    public async Task<IReadOnlyList<ProductSummary>> ListLowStock(
        [Description("Stock threshold, 0-1000. Default 5.")] int threshold = 5,
        CancellationToken ct = default)
    {
        if (threshold is < 0 or > 1_000)
        {
            throw new McpException("The threshold must be between 0 and 1000.");
        }

        return [.. (await api.GetLowStockAsync(threshold, ct)).Select(p => ProductSummary.From(p))];
    }

    [McpServerTool(Name = "get_order_summary", ReadOnly = true)]
    [Description("Summarizes an order: date, items, totals and products. Customer contact data is not included.")]
    public async Task<OrderSummary> GetOrderSummary([Description("The order number")] int orderId, CancellationToken ct = default)
    {
        var order = await api.GetOrderAsync(orderId, ct) ?? throw new McpException($"Order {orderId} does not exist.");

        // Give the model only what it needs: no customer e-mail.
        return new OrderSummary(
            order.Id,
            order.CreatedAtUtc,
            order.Lines.Sum(l => l.Quantity),
            order.Subtotal,
            order.ShippingCost,
            order.Total,
            [.. order.Lines.Select(l => new OrderSummaryLine(l.ProductId, l.ProductName, l.Quantity, l.LineTotal))]);
    }
}
