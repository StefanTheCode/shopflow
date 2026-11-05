using System.Net;
using System.Net.Http.Json;

namespace ShopFlow.Mcp;

// Typed HttpClient for the ProductsApi. Validation, business rules and the AI key all stay in the API -
// the MCP server only translates between MCP tools and HTTP endpoints.
public sealed class ShopFlowApiClient(HttpClient http)
{
    // Null when the API has no AI provider configured (503) - the caller decides what to do instead.
    public async Task<IReadOnlyList<ApiSearchHit>?> SemanticSearchAsync(string query, int take, CancellationToken ct)
    {
        using var response = await http.GetAsync($"api/products/semantic-search?q={Uri.EscapeDataString(query)}&take={take}", ct);
        if (response.StatusCode == HttpStatusCode.ServiceUnavailable)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<ApiSearchHit>>(ct) ?? [];
    }

    public async Task<IReadOnlyList<ApiProduct>> GetProductsAsync(CancellationToken ct) =>
        (await http.GetFromJsonAsync<ApiPage<ApiProduct>>("api/products?page=1&pageSize=100", ct))?.Items ?? [];

    public Task<ApiProduct?> GetProductAsync(int id, CancellationToken ct) => GetOrNullAsync<ApiProduct>($"api/products/{id}", ct);

    public async Task<IReadOnlyList<ApiProduct>> GetLowStockAsync(int threshold, CancellationToken ct) =>
        await http.GetFromJsonAsync<List<ApiProduct>>($"api/products/low-stock?threshold={threshold}", ct) ?? [];

    public Task<ApiOrder?> GetOrderAsync(int id, CancellationToken ct) => GetOrNullAsync<ApiOrder>($"api/orders/{id}", ct);

    private async Task<T?> GetOrNullAsync<T>(string path, CancellationToken ct)
    {
        using var response = await http.GetAsync(path, ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return default;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>(ct);
    }
}

// The slice of the ProductsApi contracts this server needs.
public record ApiProduct(int Id, string Name, string Description, decimal Price, int Stock, string? CategoryName);

public record ApiSearchHit(ApiProduct Product, double Similarity);

public record ApiPage<T>(IReadOnlyList<T> Items, int TotalCount);

public record ApiOrder(
    int Id,
    string CustomerEmail,
    DateTime CreatedAtUtc,
    decimal Subtotal,
    decimal ShippingCost,
    decimal Total,
    IReadOnlyList<ApiOrderLine> Lines);

public record ApiOrderLine(int ProductId, string ProductName, int Quantity, decimal UnitPrice, decimal LineTotal);
