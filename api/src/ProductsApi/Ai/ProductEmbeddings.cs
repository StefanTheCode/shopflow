using Microsoft.Extensions.AI;
using Pgvector;
using ProductsApi.Domain;
using ProductsApi.Repositories;

namespace ProductsApi.Ai;

// B2: turns product text into vectors and stores them in Postgres (pgvector).
public sealed class ProductEmbeddings(
    IEmbeddingGenerator<string, Embedding<float>> generator,
    IProductRepository products,
    ILogger<ProductEmbeddings> logger)
{
    private const int Dimensions = 1536; // must match vector(1536) in AppDbContext

    // What we embed is what we can find: name + category + description.
    public static string TextFor(Product product) =>
        $"{product.Name}. {product.Category?.Name ?? "Gift card"}. {product.Description}";

    public async Task<int> BackfillAsync(bool force, CancellationToken ct)
    {
        var pending = await products.GetForEmbeddingAsync(includeAlreadyEmbedded: force, ct);

        // One API call per batch of 100 texts, not one call per product.
        foreach (var batch in pending.Chunk(100))
        {
            var embeddings = await generator.GenerateAsync(batch.Select(TextFor), cancellationToken: ct);

            foreach (var (product, embedding) in batch.Zip(embeddings))
            {
                if (embedding.Vector.Length != Dimensions)
                {
                    throw new AiNotConfiguredException(
                        $"The embedding model returned {embedding.Vector.Length} dimensions, but the database column is vector({Dimensions}).");
                }

                product.Embedding = new Vector(embedding.Vector);
            }
        }

        await products.SaveChangesAsync(ct);
        logger.LogInformation("Embedded {Count} products", pending.Count);
        return pending.Count;
    }
}
