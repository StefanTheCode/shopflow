using ProductsApi.Contracts;
using ProductsApi.Domain;
using ProductsApi.Repositories;

namespace ProductsApi.Services;

public interface IProductService
{
    Task<PagedResult<ProductDto>> GetPageAsync(int page, int pageSize, CancellationToken ct);
    Task<ProductDto?> GetByIdAsync(int id, CancellationToken ct);
    Task<int> CountAsync(CancellationToken ct);
    Task<IReadOnlyList<ProductDto>> GetLowStockAsync(int threshold, CancellationToken ct);
    Task<ProductDto> CreateAsync(CreateProductRequest request, CancellationToken ct);
    Task<ProductDto?> UpdateAsync(int id, UpdateProductRequest request, CancellationToken ct);
    Task<bool> DeleteAsync(int id, CancellationToken ct);
}

public class ProductService(
    IProductRepository products,
    ICategoryRepository categories,
    TimeProvider time) : IProductService
{
    public Task<PagedResult<ProductDto>> GetPageAsync(int page, int pageSize, CancellationToken ct)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);
        return products.GetPageAsync(page, pageSize, ct);
    }

    public async Task<ProductDto?> GetByIdAsync(int id, CancellationToken ct)
    {
        var product = await products.GetByIdAsync(id, ct);
        return product is null ? null : ToDto(product);
    }

    public Task<int> CountAsync(CancellationToken ct) => products.CountAsync(ct);

    public async Task<IReadOnlyList<ProductDto>> GetLowStockAsync(int threshold, CancellationToken ct)
    {
        if (threshold is < 0 or > 1_000)
        {
            throw new ArgumentException("Threshold must be between 0 and 1000.", nameof(threshold));
        }

        return await products.GetLowStockAsync(threshold, ct);
    }

    public async Task<ProductDto> CreateAsync(CreateProductRequest request, CancellationToken ct)
    {
        if (request.CategoryId is int categoryId && !await categories.ExistsAsync(categoryId, ct))
        {
            throw new ArgumentException($"Category {categoryId} does not exist.", nameof(request));
        }

        var product = new Product
        {
            Name = request.Name.Trim(),
            Description = request.Description.Trim(),
            Price = request.Price,
            Stock = request.Stock,
            WeightKg = request.WeightKg,
            CategoryId = request.CategoryId,
            CreatedAtUtc = time.GetUtcNow().UtcDateTime,
        };

        await products.AddAsync(product, ct);
        await products.SaveChangesAsync(ct);

        var saved = await products.GetByIdAsync(product.Id, ct);
        return ToDto(saved!);
    }

    public async Task<ProductDto?> UpdateAsync(int id, UpdateProductRequest request, CancellationToken ct)
    {
        var product = await products.GetByIdAsync(id, ct);
        if (product is null)
        {
            return null;
        }

        product.Name = request.Name.Trim();
        product.Description = request.Description.Trim();
        product.Price = request.Price;
        product.Stock = request.Stock;
        product.CategoryId = request.CategoryId;
        product.Embedding = null; // the text may have changed - the next embeddings backfill re-embeds it

        await products.SaveChangesAsync(ct);
        return ToDto(product);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct)
    {
        var product = await products.GetByIdAsync(id, ct);
        if (product is null)
        {
            return false;
        }

        products.Remove(product);
        await products.SaveChangesAsync(ct);
        return true;
    }

    private static ProductDto ToDto(Product product) => new(
        product.Id,
        product.Name,
        product.Description,
        product.Price,
        product.Stock,
        product.Category?.Name);
}
