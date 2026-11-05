using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using Pgvector;
using Pgvector.EntityFrameworkCore;
using ProductsApi.Contracts;
using ProductsApi.Data;

namespace ProductsApi.Ai.Support;

public record RetrievedChunk(string Document, string Section, string Content, double Similarity);

// B3: the "R" in RAG. Ingest = chunk + embed + store. Search = embed the question + nearest chunks.
public sealed class PolicyStore(
    AppDbContext db,
    IEmbeddingGenerator<string, Embedding<float>> generator,
    IOptions<AiOptions> options,
    IHostEnvironment environment)
{
    public async Task<PolicyIngestResult> IngestAsync(CancellationToken ct)
    {
        var folder = Path.GetFullPath(Path.Combine(environment.ContentRootPath, options.Value.Support.PoliciesPath));
        var files = Directory.GetFiles(folder, "*.md").Order().ToList();

        var chunks = new List<Domain.PolicyChunk>();
        foreach (var file in files)
        {
            chunks.AddRange(PolicyChunker.Split(Path.GetFileName(file), await File.ReadAllTextAsync(file, ct)));
        }

        // The heading travels with the text: "Opened electronics" alone would lose the "Returns" context.
        var embeddings = await generator.GenerateAsync(chunks.Select(c => $"{c.Section}\n{c.Content}"), cancellationToken: ct);
        foreach (var (chunk, embedding) in chunks.Zip(embeddings))
        {
            chunk.Embedding = new Vector(embedding.Vector);
        }

        // Re-ingesting replaces everything: no stale chunks from an older version of a document.
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.PolicyChunks.ExecuteDeleteAsync(ct);
        db.PolicyChunks.AddRange(chunks);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return new PolicyIngestResult(files.Count, chunks.Count);
    }

    public async Task<IReadOnlyList<RetrievedChunk>> SearchAsync(string question, int take, CancellationToken ct)
    {
        var vector = new Vector(await generator.GenerateVectorAsync(question, cancellationToken: ct));

        return await db.PolicyChunks
            .AsNoTracking()
            .OrderBy(c => c.Embedding!.CosineDistance(vector))
            .Take(take)
            .Select(c => new RetrievedChunk(c.Document, c.Section, c.Content, 1 - c.Embedding!.CosineDistance(vector)))
            .ToListAsync(ct);
    }
}
