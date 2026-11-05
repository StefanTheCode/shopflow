using ProductsApi.Contracts;
using ProductsApi.Domain;
using ProductsApi.Repositories;

namespace ProductsApi.Services;

public interface IPromotionService
{
    Task<IReadOnlyList<PromotionDto>> GetAllAsync(CancellationToken ct);
    Task<PromotionDto?> GetByIdAsync(int id, CancellationToken ct);
    Task<PromotionDto> CreateAsync(CreatePromotionRequest request, CancellationToken ct);
}

public class PromotionService(IPromotionRepository promotions, ICategoryRepository categories) : IPromotionService
{
    public async Task<IReadOnlyList<PromotionDto>> GetAllAsync(CancellationToken ct) => await promotions.GetAllAsync(ct);

    public Task<PromotionDto?> GetByIdAsync(int id, CancellationToken ct) => promotions.GetByIdAsync(id, ct);

    public async Task<PromotionDto> CreateAsync(CreatePromotionRequest request, CancellationToken ct)
    {
        if (request.ValidTo < request.ValidFrom)
        {
            throw new ArgumentException("validTo must be on or after validFrom.", nameof(request));
        }

        if (!await categories.ExistsAsync(request.CategoryId, ct))
        {
            throw new ArgumentException($"Category {request.CategoryId} does not exist.", nameof(request));
        }

        if (await promotions.HasOverlapAsync(request.CategoryId, request.ValidFrom, request.ValidTo, ct))
        {
            throw new ArgumentException(
                $"Category {request.CategoryId} already has a promotion between {request.ValidFrom:yyyy-MM-dd} and {request.ValidTo:yyyy-MM-dd}.",
                nameof(request));
        }

        var promotion = new Promotion
        {
            CategoryId = request.CategoryId,
            Percent = request.Percent,
            ValidFrom = request.ValidFrom,
            ValidTo = request.ValidTo,
        };

        await promotions.AddAsync(promotion, ct);
        await promotions.SaveChangesAsync(ct);

        var saved = await promotions.GetByIdAsync(promotion.Id, ct);
        return saved!;
    }
}
