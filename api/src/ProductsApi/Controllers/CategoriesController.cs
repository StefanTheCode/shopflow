using Microsoft.AspNetCore.Mvc;
using ProductsApi.Contracts;
using ProductsApi.Repositories;
using ProductsApi.Services;

namespace ProductsApi.Controllers;

[ApiController]
[Route("api/categories")]
public class CategoriesController(ICategoryRepository categories, IProductService products) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<CategoryDto>>> GetAll(CancellationToken ct)
    {
        return Ok(await categories.GetAllAsync(ct));
    }

    [HttpGet("{id:int}/products")]
    public async Task<ActionResult<IReadOnlyList<ProductDto>>> GetProducts(int id, CancellationToken ct)
    {
        var items = await products.GetByCategoryAsync(id, ct);
        return items is null ? NotFound() : Ok(items);
    }
}
