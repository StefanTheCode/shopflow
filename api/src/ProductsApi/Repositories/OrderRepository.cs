using Microsoft.EntityFrameworkCore;
using ProductsApi.Contracts;
using ProductsApi.Data;
using ProductsApi.Domain;

namespace ProductsApi.Repositories;

public interface IOrderRepository
{
    Task<List<OrderDto>> GetAllAsync(CancellationToken ct);
    Task<Order?> GetByIdAsync(int id, CancellationToken ct);
    Task AddAsync(Order order, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}

public class OrderRepository(AppDbContext db) : IOrderRepository
{
    // One query for orders + lines + product names, projected straight into DTOs.
    // (It used to be one query for the orders and then one more per order: 1 + 1000.)
    public Task<List<OrderDto>> GetAllAsync(CancellationToken ct) =>
        db.Orders
            .AsNoTracking()
            .OrderByDescending(o => o.CreatedAtUtc)
            .Select(o => new OrderDto(
                o.Id,
                o.CustomerEmail,
                o.CreatedAtUtc,
                o.Subtotal,
                o.ShippingCost,
                o.Total,
                o.Lines
                    .OrderBy(l => l.Id)
                    .Select(l => new OrderLineDto(l.ProductId, l.Product.Name, l.Quantity, l.UnitPrice, l.LineTotal))
                    .ToList()))
            .ToListAsync(ct);

    public Task<Order?> GetByIdAsync(int id, CancellationToken ct) =>
        db.Orders
            .AsNoTracking()
            .Include(o => o.Lines).ThenInclude(l => l.Product)
            .FirstOrDefaultAsync(o => o.Id == id, ct);

    public async Task AddAsync(Order order, CancellationToken ct) =>
        await db.Orders.AddAsync(order, ct);

    public Task SaveChangesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
