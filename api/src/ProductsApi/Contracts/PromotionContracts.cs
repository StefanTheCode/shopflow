namespace ProductsApi.Contracts;

public record PromotionDto(int Id, int CategoryId, string CategoryName, int Percent, DateOnly ValidFrom, DateOnly ValidTo);

public record CreatePromotionRequest(int CategoryId, int Percent, DateOnly ValidFrom, DateOnly ValidTo);
