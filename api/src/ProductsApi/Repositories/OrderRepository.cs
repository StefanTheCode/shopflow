using Microsoft.EntityFrameworkCore;
using ProductsApi.Data;
using ProductsApi.Domain;

namespace ProductsApi.Repositories;

public interface IOrderRepository
{
    Task<List<Order>> GetAllAsync(CancellationToken ct);
    Task<List<OrderLine>> GetLinesAsync(int orderId, CancellationToken ct);
    Task<Order?> GetByIdAsync(int id, CancellationToken ct);
    Task AddAsync(Order order, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}

public class OrderRepository(AppDbContext db) : IOrderRepository
{
    public Task<List<Order>> GetAllAsync(CancellationToken ct) =>
        db.Orders
            .AsNoTracking()
            .OrderByDescending(o => o.CreatedAtUtc)
            .ToListAsync(ct);

    public Task<List<OrderLine>> GetLinesAsync(int orderId, CancellationToken ct) =>
        db.OrderLines
            .AsNoTracking()
            .Include(l => l.Product)
            .Where(l => l.OrderId == orderId)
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
