using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductsApi.Data;
using ProductsApi.Reports;

namespace ProductsApi.Controllers;

[ApiController]
[Route("api/reports")]
public class ReportsController(AppDbContext db) : ControllerBase
{
    /// <summary>
    /// Monthly sales report as JSON. The format is a contract with the finance team's Excel macro - don't change it.
    /// </summary>
    /// <param name="year">Report year, e.g. 2026.</param>
    /// <param name="month">Report month, 1-12.</param>
    [HttpGet("sales")]
    public async Task<IActionResult> Sales([FromQuery] int year, [FromQuery] int month, CancellationToken ct)
    {
        var from = new DateTime(year, month, 1, 0, 0, 0, DateTimeKind.Utc);
        var to = from.AddMonths(1);

        var lines = await db.OrderLines
            .AsNoTracking()
            .Where(l => db.Orders.Any(o => o.Id == l.OrderId && o.CreatedAtUtc >= from && o.CreatedAtUtc < to))
            .Select(l => new SaleLine(l.Product.Name, l.Product.Category != null ? l.Product.Category.Name : null, l.Quantity, l.LineTotal))
            .ToListAsync(ct);

        var json = SalesReportBuilder.Build(year, month, lines);
        return Content(json, "application/json");
    }
}
