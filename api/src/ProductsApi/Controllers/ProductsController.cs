using Microsoft.AspNetCore.Mvc;
using ProductsApi.Contracts;
using ProductsApi.Services;

namespace ProductsApi.Controllers;

[ApiController]
[Route("api/products")]
public class ProductsController(IProductService products) : ControllerBase
{
    /// <summary>
    /// Lists products page by page, ordered by id, with today's discounted prices.
    /// </summary>
    /// <param name="page">Page number, starting at 1.</param>
    /// <param name="pageSize">Items per page (1-100).</param>
    /// <param name="categoryId">Only products in this category.</param>
    [HttpGet]
    public async Task<ActionResult<PagedResult<ProductDto>>> GetPage(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] int? categoryId = null,
        CancellationToken ct = default)
    {
        return Ok(await products.GetPageAsync(page, pageSize, categoryId, ct));
    }

    /// <summary>
    /// Gets one product with its category and today's discounted price.
    /// </summary>
    /// <param name="id">The product id.</param>
    /// <response code="200">The product.</response>
    /// <response code="404">The product does not exist.</response>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProductDto>> GetById(int id, CancellationToken ct)
    {
        var product = await products.GetByIdAsync(id, ct);
        return product is null ? NotFound() : Ok(product);
    }

    /// <summary>
    /// Lists products added in the last <paramref name="days"/> days, newest first.
    /// </summary>
    /// <param name="days">How many days back to look (1-365, default 30).</param>
    /// <response code="200">The new products (may be empty).</response>
    /// <response code="400">days is outside 1-365.</response>
    [HttpGet("new")]
    public async Task<ActionResult<IReadOnlyList<ProductDto>>> GetNew([FromQuery] int days = 30, CancellationToken ct = default)
    {
        return Ok(await products.GetNewAsync(days, ct));
    }

    /// <summary>
    /// Lists products with stock at or below <paramref name="threshold"/>, lowest stock first.
    /// </summary>
    /// <param name="threshold">Stock level to alert on (0-1000, default 5).</param>
    /// <response code="200">The low-stock products (empty when none).</response>
    /// <response code="400">threshold is outside 0-1000.</response>
    [HttpGet("low-stock")]
    public async Task<ActionResult<IReadOnlyList<LowStockProductDto>>> GetLowStock([FromQuery] int threshold = 5, CancellationToken ct = default)
    {
        return Ok(await products.GetLowStockAsync(threshold, ct));
    }

    /// <summary>
    /// Counts all products.
    /// </summary>
    [HttpGet("count")]
    public async Task<ActionResult<int>> Count(CancellationToken ct)
    {
        return Ok(await products.CountAsync(ct));
    }

    /// <summary>
    /// Creates a product.
    /// </summary>
    /// <param name="request">Name, description, price, stock, weight and an optional category.</param>
    /// <response code="201">The created product.</response>
    /// <response code="400">Invalid request or unknown category.</response>
    [HttpPost]
    public async Task<ActionResult<ProductDto>> Create(CreateProductRequest request, CancellationToken ct)
    {
        var created = await products.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>
    /// Replaces a product's name, description, price, stock and category.
    /// </summary>
    /// <param name="id">The product id.</param>
    /// <param name="request">The new values.</param>
    /// <response code="200">The updated product.</response>
    /// <response code="404">The product does not exist.</response>
    [HttpPut("{id:int}")]
    public async Task<ActionResult<ProductDto>> Update(int id, UpdateProductRequest request, CancellationToken ct)
    {
        var updated = await products.UpdateAsync(id, request, ct);
        return updated is null ? NotFound() : Ok(updated);
    }

    /// <summary>
    /// Deletes a product.
    /// </summary>
    /// <param name="id">The product id.</param>
    /// <response code="204">Deleted.</response>
    /// <response code="404">The product does not exist.</response>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        return await products.DeleteAsync(id, ct) ? NoContent() : NotFound();
    }
}
