using System.ComponentModel.DataAnnotations;

namespace ProductsApi.Contracts;

public record ProductDto(
    int Id,
    string Name,
    string Description,
    decimal Price,
    int Stock,
    string? CategoryName,
    int? CategoryId = null,
    decimal? DiscountedPrice = null); // price after today's category promotion, null when there is none

public record LowStockProductDto(int Id, string Name, string? CategoryName, int Stock);

public record CreateProductRequest(
    [Required, StringLength(120)] string Name,
    [StringLength(2000)] string Description,
    [Range(0.01, 100_000)] decimal Price,
    [Range(0, 1_000_000)] int Stock,
    [Range(0, 1_000)] decimal WeightKg,
    int? CategoryId);

public record UpdateProductRequest(
    [Required, StringLength(120)] string Name,
    [StringLength(2000)] string Description,
    [Range(0.01, 100_000)] decimal Price,
    [Range(0, 1_000_000)] int Stock,
    int? CategoryId);

public record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);
