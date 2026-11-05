using Microsoft.AspNetCore.Mvc;
using ProductsApi.Contracts;
using ProductsApi.Repositories;
using ProductsApi.Services;

namespace ProductsApi.Controllers;

[ApiController]
[Route("api/categories")]
public class CategoriesController(ICategoryRepository categories, IProductService products) : ControllerBase
{
    /// <summary>
    /// Lists all categories with the number of products in each, ordered by name.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<List<CategoryDto>>> GetAll(CancellationToken ct)
    {
        return Ok(await categories.GetAllAsync(ct));
    }

    /// <summary>
    /// Lists the products of one category, ordered by name, with today's discounted prices.
    /// </summary>
    /// <param name="id">The category id.</param>
    /// <response code="200">The products (empty when the category has none).</response>
    /// <response code="404">The category does not exist.</response>
    [HttpGet("{id:int}/products")]
    public async Task<ActionResult<IReadOnlyList<ProductDto>>> GetProducts(int id, CancellationToken ct)
    {
        var items = await products.GetByCategoryAsync(id, ct);
        return items is null ? NotFound() : Ok(items);
    }
}
