using Microsoft.AspNetCore.Mvc;
using ProductsApi.Contracts;
using ProductsApi.Services;

namespace ProductsApi.Controllers;

[ApiController]
[Route("api/promotions")]
public class PromotionsController(IPromotionService promotions) : ControllerBase
{
    /// <summary>
    /// Lists all category promotions, ordered by start date.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PromotionDto>>> GetAll(CancellationToken ct)
    {
        return Ok(await promotions.GetAllAsync(ct));
    }

    /// <summary>
    /// Gets one promotion.
    /// </summary>
    /// <param name="id">The promotion id.</param>
    /// <response code="200">The promotion.</response>
    /// <response code="404">The promotion does not exist.</response>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<PromotionDto>> GetById(int id, CancellationToken ct)
    {
        var promotion = await promotions.GetByIdAsync(id, ct);
        return promotion is null ? NotFound() : Ok(promotion);
    }

    /// <summary>
    /// Creates a percent-off promotion for one category, valid from validFrom to validTo (UTC dates, inclusive).
    /// </summary>
    /// <param name="request">Category, percent (1-90) and the validity window.</param>
    /// <response code="201">The created promotion.</response>
    /// <response code="400">Invalid percent or dates, unknown category, or it overlaps another promotion for the same category.</response>
    [HttpPost]
    public async Task<ActionResult<PromotionDto>> Create(CreatePromotionRequest request, CancellationToken ct)
    {
        var created = await promotions.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }
}
