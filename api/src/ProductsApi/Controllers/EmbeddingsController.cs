using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ProductsApi.Ai;
using ProductsApi.Contracts;

namespace ProductsApi.Controllers;

[ApiController]
[Route("api/ai/embeddings")]
[EnableRateLimiting(AiRateLimits.Policy)]
public class EmbeddingsController(ProductEmbeddings embeddings) : ControllerBase
{
    // Embeds every product that has no vector yet. ?force=true re-embeds everything (e.g. after a model change).
    [HttpPost("backfill")]
    public async Task<ActionResult<EmbeddingBackfillResult>> Backfill([FromQuery] bool force = false, CancellationToken ct = default)
    {
        return Ok(new EmbeddingBackfillResult(await embeddings.BackfillAsync(force, ct)));
    }
}
