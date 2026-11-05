using System.Text;
using Microsoft.AspNetCore.Mvc;
using ProductsApi.Contracts;
using ProductsApi.Services;

namespace ProductsApi.Controllers;

[ApiController]
[Route("api/orders")]
public class OrdersController(IOrderService orders) : ControllerBase
{
    /// <summary>
    /// Lists all orders with their lines, newest first.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<OrderDto>>> GetAll(CancellationToken ct)
    {
        return Ok(await orders.GetAllAsync(ct));
    }

    /// <summary>
    /// Downloads all orders as a CSV file (orders.csv) for the finance team.
    /// </summary>
    /// <response code="200">CSV with the columns OrderId, CreatedAtUtc, CustomerEmail, Items, Subtotal, ShippingCost, Total.</response>
    [HttpGet("export.csv")]
    public async Task<IActionResult> ExportCsv(CancellationToken ct)
    {
        var csv = await orders.ExportCsvAsync(ct);
        return File(Encoding.UTF8.GetBytes(csv), "text/csv", "orders.csv");
    }

    /// <summary>
    /// Gets one order with its lines.
    /// </summary>
    /// <param name="id">The order id.</param>
    /// <response code="200">The order.</response>
    /// <response code="404">The order does not exist.</response>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<OrderDto>> GetById(int id, CancellationToken ct)
    {
        var order = await orders.GetByIdAsync(id, ct);
        return order is null ? NotFound() : Ok(order);
    }

    /// <summary>
    /// Creates an order. Unit prices come from the pricing engine (tier, coupon, quantity); shipping is free from $100.
    /// </summary>
    /// <param name="request">Customer, tier, optional coupon code and at least one line.</param>
    /// <response code="201">The created order.</response>
    /// <response code="400">Invalid request: no lines, unknown product or invalid quantity.</response>
    [HttpPost]
    public async Task<ActionResult<OrderDto>> Create(CreateOrderRequest request, CancellationToken ct)
    {
        var created = await orders.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }
}
