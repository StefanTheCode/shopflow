using System.ComponentModel.DataAnnotations;
using ProductsApi.Domain;

namespace ProductsApi.Contracts;

public record OrderDto(
    int Id,
    string CustomerEmail,
    DateTime CreatedAtUtc,
    decimal Subtotal,
    decimal ShippingCost,
    decimal Total,
    IReadOnlyList<OrderLineDto> Lines);

public record OrderLineDto(int ProductId, string ProductName, int Quantity, decimal UnitPrice, decimal LineTotal);

public record CreateOrderRequest(
    [Required, EmailAddress] string CustomerEmail,
    CustomerTier Tier,
    string? CouponCode,
    [Required, MinLength(1, ErrorMessage = "An order needs at least one line.")] List<CreateOrderLine> Lines);

public record CreateOrderLine(int ProductId, [Range(1, 1_000)] int Quantity);
