using Pgvector;

namespace ProductsApi.Domain;

public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public decimal Price { get; set; }
    public int Stock { get; set; }
    public decimal WeightKg { get; set; }

    public int? CategoryId { get; set; }
    public Category? Category { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    // Semantic search (B2): text-embedding-3-small vector of name + category + description.
    // Null until POST /api/ai/embeddings/backfill runs, and again after the text changes.
    public Vector? Embedding { get; set; }
}
