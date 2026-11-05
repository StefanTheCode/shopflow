using Microsoft.AspNetCore.Mvc;
using ProductsApi.Contracts;
using ProductsApi.Repositories;

namespace ProductsApi.Controllers;

[ApiController]
[Route("api/categories")]
public class CategoriesController(ICategoryRepository categories) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<CategoryDto>>> GetAll(CancellationToken ct)
    {
        return Ok(await categories.GetAllAsync(ct));
    }
}
