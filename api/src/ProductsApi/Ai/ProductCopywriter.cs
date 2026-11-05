using System.Globalization;
using Microsoft.Extensions.AI;
using ProductsApi.Contracts;
using ProductsApi.Repositories;

namespace ProductsApi.Ai;

// B1: one LLM call, typed result. IChatClient doesn't know (or care) which provider is behind it.
public sealed class ProductCopywriter(IChatClient chat, IProductRepository products)
{
    private const string SystemPrompt = """
        You are the copywriter for ShopFlow, an online store for a developer's desk and weekends outdoors.
        Write in a friendly, confident voice for developers.
        Use only the facts in the product data. Never invent specs, prices, discounts or reviews.
        """;

    public async Task<ProductCopy?> WriteAsync(int productId, CancellationToken ct)
    {
        var product = await products.GetByIdAsync(productId, ct);
        if (product is null)
        {
            return null;
        }

        // Invariant culture: the prompt must say "$139.00" on every machine, not "139,00".
        var productData = string.Create(CultureInfo.InvariantCulture, $"""
            Name: {product.Name}
            Category: {product.Category?.Name ?? "Gift cards"}
            Price: ${product.Price:0.00}
            Facts: {product.Description}
            """);

        ChatMessage[] messages =
        [
            new(ChatRole.System, SystemPrompt),
            new(ChatRole.User, $"Write marketing copy for this product.\n\n{productData}"),
        ];

        var response = await chat.GetResponseAsync<ProductCopy>(messages, cancellationToken: ct);

        return response.TryGetResult(out var copy)
            ? copy
            : throw new AiInvalidOutputException($"The model did not return valid product copy: {response.Text}");
    }
}
