using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ProductsApi.Ai;
using ProductsApi.Contracts;
using ProductsApi.Services;

namespace ProductsApi.Controllers;

[ApiController]
[Route("api/products")]
public class ProductsController(IProductService products) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<ProductDto>>> GetPage(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        return Ok(await products.GetPageAsync(page, pageSize, ct));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProductDto>> GetById(int id, CancellationToken ct)
    {
        var product = await products.GetByIdAsync(id, ct);
        return product is null ? NotFound() : Ok(product);
    }

    [HttpGet("count")]
    public async Task<ActionResult<int>> Count(CancellationToken ct)
    {
        return Ok(await products.CountAsync(ct));
    }

    [HttpGet("low-stock")]
    public async Task<ActionResult<IReadOnlyList<ProductDto>>> GetLowStock([FromQuery] int threshold = 5, CancellationToken ct = default)
    {
        return Ok(await products.GetLowStockAsync(threshold, ct));
    }

    // Search by meaning, not by keywords. ProductSearch is injected per action, so the rest
    // of this controller keeps working when no AI provider is configured.
    [HttpGet("semantic-search")]
    [EnableRateLimiting(AiRateLimits.Policy)]
    public async Task<ActionResult<IReadOnlyList<ProductSearchResult>>> SemanticSearch(
        [FromQuery] string q,
        [FromServices] ProductSearch search,
        [FromQuery] int take = 5,
        CancellationToken ct = default)
    {
        return Ok(await search.SearchAsync(q, take, ct));
    }

    [HttpPost]
    public async Task<ActionResult<ProductDto>> Create(CreateProductRequest request, CancellationToken ct)
    {
        var created = await products.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ProductDto>> Update(int id, UpdateProductRequest request, CancellationToken ct)
    {
        var updated = await products.UpdateAsync(id, request, ct);
        return updated is null ? NotFound() : Ok(updated);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        return await products.DeleteAsync(id, ct) ? NoContent() : NotFound();
    }
}
