using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ProductsApi.Ai;
using ProductsApi.Contracts;

namespace ProductsApi.Controllers;

[ApiController]
[Route("api/ai/products")]
[EnableRateLimiting(AiRateLimits.Policy)]
public class CopywriterController(ProductCopywriter copywriter) : ControllerBase
{
    [HttpPost("{id:int}/copy")]
    public async Task<ActionResult<ProductCopy>> GenerateCopy(int id, CancellationToken ct)
    {
        var copy = await copywriter.WriteAsync(id, ct);
        return copy is null ? NotFound() : Ok(copy);
    }
}
