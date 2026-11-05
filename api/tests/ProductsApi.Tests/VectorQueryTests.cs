using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pgvector;
using ProductsApi.Data;
using ProductsApi.Repositories;

namespace ProductsApi.Tests;

// Proves the SQL side on its own: hand-made vectors, cosine distance ordering in Postgres.
public class VectorQueryTests(ProductsApiFactory factory) : IClassFixture<ProductsApiFactory>
{
    [Fact]
    public async Task SearchByEmbedding_OrdersByCosineDistance_AndSkipsProductsWithoutVectors()
    {
        _ = factory.CreateClient(); // starts the app: migrate + seed
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var ct = TestContext.Current.CancellationToken;

        await db.Products.ExecuteUpdateAsync(s => s.SetProperty(p => p.Embedding, (Vector?)null), ct);
        await SetEmbedding(db, productId: 1, Axis(x: 1f, y: 0f), ct);    // exactly the query direction
        await SetEmbedding(db, productId: 2, Axis(x: 0.8f, y: 0.6f), ct); // close
        await SetEmbedding(db, productId: 3, Axis(x: 0f, y: 1f), ct);    // orthogonal

        var hits = await new ProductRepository(db).SearchByEmbeddingAsync(Axis(x: 1f, y: 0f), take: 10, ct);

        hits.Select(h => h.Product.Id).Should().Equal(1, 2, 3);
        hits[0].Similarity.Should().BeApproximately(1.0, 1e-6);
        hits[1].Similarity.Should().BeApproximately(0.8, 1e-6);
        hits[2].Similarity.Should().BeApproximately(0.0, 1e-6);
    }

    private static Vector Axis(float x, float y)
    {
        var values = new float[1536];
        values[0] = x;
        values[1] = y;
        return new Vector(values);
    }

    private static Task SetEmbedding(AppDbContext db, int productId, Vector vector, CancellationToken ct) =>
        db.Products.Where(p => p.Id == productId).ExecuteUpdateAsync(s => s.SetProperty(p => p.Embedding, vector), ct);
}
