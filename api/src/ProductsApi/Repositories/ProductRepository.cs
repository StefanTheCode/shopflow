using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using ProductsApi.Contracts;
using ProductsApi.Data;
using ProductsApi.Domain;

namespace ProductsApi.Repositories;

public interface IProductRepository
{
    Task<PagedResult<ProductDto>> GetPageAsync(int page, int pageSize, int? categoryId, CancellationToken ct);
    Task<Product?> GetByIdAsync(int id, CancellationToken ct);
    Task<IReadOnlyList<ProductDto>> GetCreatedBetweenAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct);
    Task<IReadOnlyList<ProductDto>> GetByCategoryAsync(int categoryId, CancellationToken ct);
    Task<IReadOnlyList<LowStockProductDto>> GetLowStockAsync(int threshold, CancellationToken ct);
    Task<int> CountAsync(CancellationToken ct);
    Task<List<Product>> GetByIdsAsync(IEnumerable<int> ids, CancellationToken ct);
    Task AddAsync(Product product, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
    void Remove(Product product);
}

public class ProductRepository(AppDbContext db) : IProductRepository
{
    private static readonly Expression<Func<Product, ProductDto>> ToDto = p => new ProductDto(
        p.Id,
        p.Name,
        p.Description,
        p.Price,
        p.Stock,
        p.Category != null ? p.Category.Name : null,
        p.CategoryId,
        null);

    public async Task<PagedResult<ProductDto>> GetPageAsync(int page, int pageSize, int? categoryId, CancellationToken ct)
    {
        var query = db.Products.AsNoTracking();
        if (categoryId is not null)
        {
            query = query.Where(p => p.CategoryId == categoryId);
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderBy(p => p.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(ToDto)
            .ToListAsync(ct);

        return new PagedResult<ProductDto>(items, page, pageSize, total);
    }

    public Task<Product?> GetByIdAsync(int id, CancellationToken ct) =>
        db.Products
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<IReadOnlyList<ProductDto>> GetCreatedBetweenAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct) =>
        await db.Products
            .AsNoTracking()
            .Where(p => p.CreatedAtUtc >= fromUtc && p.CreatedAtUtc <= toUtc)
            .OrderByDescending(p => p.CreatedAtUtc)
            .ThenBy(p => p.Id)
            .Select(ToDto)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<ProductDto>> GetByCategoryAsync(int categoryId, CancellationToken ct) =>
        await db.Products
            .AsNoTracking()
            .Where(p => p.CategoryId == categoryId)
            .OrderBy(p => p.Name)
            .Select(ToDto)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<LowStockProductDto>> GetLowStockAsync(int threshold, CancellationToken ct) =>
        await db.Products
            .AsNoTracking()
            .Where(p => p.Stock <= threshold)
            .OrderBy(p => p.Stock)
            .ThenBy(p => p.Name)
            .Select(p => new LowStockProductDto(p.Id, p.Name, p.Category != null ? p.Category.Name : null, p.Stock))
            .ToListAsync(ct);

    public Task<int> CountAsync(CancellationToken ct) =>
        db.Products.CountAsync(ct);

    public Task<List<Product>> GetByIdsAsync(IEnumerable<int> ids, CancellationToken ct) =>
        db.Products
            .Include(p => p.Category)
            .Where(p => ids.Contains(p.Id))
            .ToListAsync(ct);

    public async Task AddAsync(Product product, CancellationToken ct) =>
        await db.Products.AddAsync(product, ct);

    public void Remove(Product product) => db.Products.Remove(product);

    public Task SaveChangesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
