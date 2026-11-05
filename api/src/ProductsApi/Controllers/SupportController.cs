using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ProductsApi.Ai;
using ProductsApi.Ai.Support;
using ProductsApi.Contracts;

namespace ProductsApi.Controllers;

[ApiController]
[Route("api/support")]
[EnableRateLimiting(AiRateLimits.Policy)]
public class SupportController : ControllerBase
{
    // Reads docs/policies/*.md, chunks + embeds them and replaces the PolicyChunks table.
    [HttpPost("ingest")]
    public async Task<ActionResult<PolicyIngestResult>> Ingest([FromServices] PolicyStore policies, CancellationToken ct)
    {
        return Ok(await policies.IngestAsync(ct));
    }

    [HttpPost("ask")]
    public async Task<ActionResult<SupportAnswer>> Ask(
        AskRequest request, [FromServices] SupportAssistant assistant, CancellationToken ct)
    {
        return Ok(await assistant.AskAsync(request.Question, ct));
    }
}
