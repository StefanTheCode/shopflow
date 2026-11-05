using Microsoft.EntityFrameworkCore;
using ProductsApi.Contracts;
using ProductsApi.Data;

namespace ProductsApi.Repositories;

public interface ICategoryRepository
{
    Task<List<CategoryDto>> GetAllAsync(CancellationToken ct);
    Task<bool> ExistsAsync(int id, CancellationToken ct);
}

public class CategoryRepository(AppDbContext db) : ICategoryRepository
{
    public Task<List<CategoryDto>> GetAllAsync(CancellationToken ct) =>
        db.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CategoryDto(c.Id, c.Name, c.Products.Count))
            .ToListAsync(ct);

    public Task<bool> ExistsAsync(int id, CancellationToken ct) =>
        db.Categories.AnyAsync(c => c.Id == id, ct);
}
