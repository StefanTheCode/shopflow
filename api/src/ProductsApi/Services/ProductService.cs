using ProductsApi.Contracts;
using ProductsApi.Domain;
using ProductsApi.Repositories;

namespace ProductsApi.Services;

public interface IProductService
{
    Task<PagedResult<ProductDto>> GetPageAsync(int page, int pageSize, int? categoryId, CancellationToken ct);
    Task<ProductDto?> GetByIdAsync(int id, CancellationToken ct);
    Task<IReadOnlyList<ProductDto>> GetNewAsync(int days, CancellationToken ct);
    Task<IReadOnlyList<ProductDto>?> GetByCategoryAsync(int categoryId, CancellationToken ct);
    Task<IReadOnlyList<LowStockProductDto>> GetLowStockAsync(int threshold, CancellationToken ct);
    Task<int> CountAsync(CancellationToken ct);
    Task<ProductDto> CreateAsync(CreateProductRequest request, CancellationToken ct);
    Task<ProductDto?> UpdateAsync(int id, UpdateProductRequest request, CancellationToken ct);
    Task<bool> DeleteAsync(int id, CancellationToken ct);
}

public class ProductService(
    IProductRepository products,
    ICategoryRepository categories,
    IPromotionRepository promotions,
    TimeProvider time) : IProductService
{
    public async Task<PagedResult<ProductDto>> GetPageAsync(int page, int pageSize, int? categoryId, CancellationToken ct)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var result = await products.GetPageAsync(page, pageSize, categoryId, ct);
        var active = await GetActivePromotionsAsync(ct);

        return result with
        {
            Items = result.Items
                .Select(p => p with { DiscountedPrice = DiscountedPrice(p.Price, p.CategoryId, active) })
                .ToList(),
        };
    }

    public async Task<ProductDto?> GetByIdAsync(int id, CancellationToken ct)
    {
        var product = await products.GetByIdAsync(id, ct);
        if (product is null)
        {
            return null;
        }

        var active = await GetActivePromotionsAsync(ct);
        return ToDto(product) with { DiscountedPrice = DiscountedPrice(product.Price, product.CategoryId, active) };
    }

    public Task<IReadOnlyList<ProductDto>> GetNewAsync(int days, CancellationToken ct)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(days, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(days, 365);

        var now = time.GetUtcNow().UtcDateTime;
        return products.GetCreatedBetweenAsync(now.AddDays(-days), now, ct);
    }

    // null when the category does not exist (an existing category without products gives an empty list).
    public async Task<IReadOnlyList<ProductDto>?> GetByCategoryAsync(int categoryId, CancellationToken ct)
    {
        if (!await categories.ExistsAsync(categoryId, ct))
        {
            return null;
        }

        var items = await products.GetByCategoryAsync(categoryId, ct);
        var active = await GetActivePromotionsAsync(ct);

        return items
            .Select(p => p with { DiscountedPrice = DiscountedPrice(p.Price, p.CategoryId, active) })
            .ToList();
    }

    public Task<IReadOnlyList<LowStockProductDto>> GetLowStockAsync(int threshold, CancellationToken ct)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(threshold);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(threshold, 1000);

        return products.GetLowStockAsync(threshold, ct);
    }

    public Task<int> CountAsync(CancellationToken ct) => products.CountAsync(ct);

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

    private async Task<ActivePromotions> GetActivePromotionsAsync(CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        return new ActivePromotions(today, await promotions.GetActiveAsync(today, ct));
    }

    private static decimal? DiscountedPrice(decimal price, int? categoryId, ActivePromotions active)
    {
        var promotion = active.Promotions.FirstOrDefault(p => p.AppliesTo(categoryId, active.Today));
        if (promotion is null)
        {
            return null;
        }

        var discounted = promotion.ApplyTo(price);
        return discounted < price ? discounted : null;
    }

    private static ProductDto ToDto(Product product) => new(
        product.Id,
        product.Name,
        product.Description,
        product.Price,
        product.Stock,
        product.Category?.Name,
        product.CategoryId);

    private sealed record ActivePromotions(DateOnly Today, IReadOnlyList<Promotion> Promotions);
}
