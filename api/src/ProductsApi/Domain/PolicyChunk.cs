using Pgvector;

namespace ProductsApi.Domain;

// B3: one section of a policy document (docs/policies/*.md) plus its embedding - the unit RAG retrieves.
public class PolicyChunk
{
    public int Id { get; set; }

    // File name, e.g. "returns.md".
    public string Document { get; set; } = "";

    // Heading path, e.g. "Returns and refunds > Opened electronics".
    public string Section { get; set; } = "";

    public string Content { get; set; } = "";

    public Vector? Embedding { get; set; }
}
