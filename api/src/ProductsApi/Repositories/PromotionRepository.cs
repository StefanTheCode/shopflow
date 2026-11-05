using Microsoft.EntityFrameworkCore;
using ProductsApi.Contracts;
using ProductsApi.Data;
using ProductsApi.Domain;

namespace ProductsApi.Repositories;

public interface IPromotionRepository
{
    Task<List<PromotionDto>> GetAllAsync(CancellationToken ct);
    Task<PromotionDto?> GetByIdAsync(int id, CancellationToken ct);
    Task<List<Promotion>> GetActiveAsync(DateOnly date, CancellationToken ct);
    Task<bool> HasOverlapAsync(int categoryId, DateOnly validFrom, DateOnly validTo, CancellationToken ct);
    Task AddAsync(Promotion promotion, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}

public class PromotionRepository(AppDbContext db) : IPromotionRepository
{
    public Task<List<PromotionDto>> GetAllAsync(CancellationToken ct) =>
        db.Promotions
            .AsNoTracking()
            .OrderBy(p => p.ValidFrom)
            .ThenBy(p => p.Id)
            .Select(p => new PromotionDto(p.Id, p.CategoryId, p.Category.Name, p.Percent, p.ValidFrom, p.ValidTo))
            .ToListAsync(ct);

    public Task<PromotionDto?> GetByIdAsync(int id, CancellationToken ct) =>
        db.Promotions
            .AsNoTracking()
            .Where(p => p.Id == id)
            .Select(p => new PromotionDto(p.Id, p.CategoryId, p.Category.Name, p.Percent, p.ValidFrom, p.ValidTo))
            .FirstOrDefaultAsync(ct);

    public Task<List<Promotion>> GetActiveAsync(DateOnly date, CancellationToken ct) =>
        db.Promotions
            .AsNoTracking()
            .Where(p => p.ValidFrom <= date && p.ValidTo >= date)
            .ToListAsync(ct);

    public Task<bool> HasOverlapAsync(int categoryId, DateOnly validFrom, DateOnly validTo, CancellationToken ct) =>
        db.Promotions.AnyAsync(p => p.CategoryId == categoryId && p.ValidFrom <= validTo && validFrom <= p.ValidTo, ct);

    public async Task AddAsync(Promotion promotion, CancellationToken ct) =>
        await db.Promotions.AddAsync(promotion, ct);

    public Task SaveChangesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
