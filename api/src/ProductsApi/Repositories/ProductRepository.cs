using Microsoft.EntityFrameworkCore;
using Pgvector;
using Pgvector.EntityFrameworkCore;
using ProductsApi.Contracts;
using ProductsApi.Data;
using ProductsApi.Domain;

namespace ProductsApi.Repositories;

public interface IProductRepository
{
    Task<PagedResult<ProductDto>> GetPageAsync(int page, int pageSize, CancellationToken ct);
    Task<Product?> GetByIdAsync(int id, CancellationToken ct);
    Task<int> CountAsync(CancellationToken ct);
    Task<List<Product>> GetByIdsAsync(IEnumerable<int> ids, CancellationToken ct);
    Task<List<ProductDto>> GetLowStockAsync(int threshold, CancellationToken ct);
    Task<List<Product>> GetForEmbeddingAsync(bool includeAlreadyEmbedded, CancellationToken ct);
    Task<List<ProductSearchResult>> SearchByEmbeddingAsync(Vector query, int take, CancellationToken ct);
    Task AddAsync(Product product, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
    void Remove(Product product);
}

public class ProductRepository(AppDbContext db) : IProductRepository
{
    public async Task<PagedResult<ProductDto>> GetPageAsync(int page, int pageSize, CancellationToken ct)
    {
        var query = db.Products.AsNoTracking().OrderBy(p => p.Id);

        var total = await query.CountAsync(ct);
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new ProductDto(
                p.Id,
                p.Name,
                p.Description,
                p.Price,
                p.Stock,
                p.Category != null ? p.Category.Name : null))
            .ToListAsync(ct);

        return new PagedResult<ProductDto>(items, page, pageSize, total);
    }

    public Task<Product?> GetByIdAsync(int id, CancellationToken ct) =>
        db.Products
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Id == id, ct);

    public Task<int> CountAsync(CancellationToken ct) =>
        db.Products.CountAsync(ct);

    public Task<List<Product>> GetByIdsAsync(IEnumerable<int> ids, CancellationToken ct) =>
        db.Products
            .Include(p => p.Category)
            .Where(p => ids.Contains(p.Id))
            .ToListAsync(ct);

    public Task<List<ProductDto>> GetLowStockAsync(int threshold, CancellationToken ct) =>
        db.Products
            .AsNoTracking()
            .Where(p => p.Stock <= threshold)
            .OrderBy(p => p.Stock).ThenBy(p => p.Id)
            .Select(p => new ProductDto(p.Id, p.Name, p.Description, p.Price, p.Stock, p.Category != null ? p.Category.Name : null))
            .ToListAsync(ct);

    public Task<List<Product>> GetForEmbeddingAsync(bool includeAlreadyEmbedded, CancellationToken ct) =>
        db.Products
            .Include(p => p.Category)
            .Where(p => includeAlreadyEmbedded || p.Embedding == null)
            .OrderBy(p => p.Id)
            .ToListAsync(ct);

    // Nearest neighbours by cosine distance (pgvector operator <=>). Similarity = 1 - distance.
    public Task<List<ProductSearchResult>> SearchByEmbeddingAsync(Vector query, int take, CancellationToken ct) =>
        db.Products
            .AsNoTracking()
            .Where(p => p.Embedding != null)
            .OrderBy(p => p.Embedding!.CosineDistance(query))
            .Take(take)
            .Select(p => new ProductSearchResult(
                new ProductDto(p.Id, p.Name, p.Description, p.Price, p.Stock, p.Category != null ? p.Category.Name : null),
                1 - p.Embedding!.CosineDistance(query)))
            .ToListAsync(ct);

    public async Task AddAsync(Product product, CancellationToken ct) =>
        await db.Products.AddAsync(product, ct);

    public void Remove(Product product) => db.Products.Remove(product);

    public Task SaveChangesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
