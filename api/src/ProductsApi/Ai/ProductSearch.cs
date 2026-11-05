using Microsoft.Extensions.AI;
using Pgvector;
using ProductsApi.Contracts;
using ProductsApi.Repositories;

namespace ProductsApi.Ai;

// B2: embed the question with the SAME model as the products, then let Postgres find the nearest vectors.
public sealed class ProductSearch(IEmbeddingGenerator<string, Embedding<float>> generator, IProductRepository products)
{
    public async Task<IReadOnlyList<ProductSearchResult>> SearchAsync(string query, int take, CancellationToken ct)
    {
        var vector = await generator.GenerateVectorAsync(query, cancellationToken: ct);
        return await products.SearchByEmbeddingAsync(new Vector(vector), Math.Clamp(take, 1, 20), ct);
    }
}
