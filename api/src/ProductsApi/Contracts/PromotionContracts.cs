using System.ComponentModel.DataAnnotations;

namespace ProductsApi.Contracts;

public record PromotionDto(int Id, int CategoryId, string CategoryName, int Percent, DateOnly ValidFrom, DateOnly ValidTo);

public record CreatePromotionRequest(int CategoryId, [Range(1, 90)] int Percent, DateOnly ValidFrom, DateOnly ValidTo);
