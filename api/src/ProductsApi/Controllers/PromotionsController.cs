using Microsoft.AspNetCore.Mvc;
using ProductsApi.Contracts;
using ProductsApi.Services;

namespace ProductsApi.Controllers;

[ApiController]
[Route("api/promotions")]
public class PromotionsController(IPromotionService promotions) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PromotionDto>>> GetAll()
    {
        return Ok(await promotions.GetAllAsync());
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<PromotionDto>> GetById(int id, CancellationToken ct)
    {
        var promotion = await promotions.GetByIdAsync(id, ct);
        return promotion is null ? NotFound() : Ok(promotion);
    }

    [HttpPost]
    public async Task<ActionResult<PromotionDto>> Create(CreatePromotionRequest request, CancellationToken ct)
    {
        var created = await promotions.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }
}
