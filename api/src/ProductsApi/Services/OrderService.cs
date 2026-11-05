using ProductsApi.Contracts;
using ProductsApi.Domain;
using ProductsApi.Legacy;
using ProductsApi.Repositories;

namespace ProductsApi.Services;

public interface IOrderService
{
    Task<IReadOnlyList<OrderDto>> GetAllAsync(CancellationToken ct);
    Task<OrderDto?> GetByIdAsync(int id, CancellationToken ct);
    Task<OrderDto> CreateAsync(CreateOrderRequest request, CancellationToken ct);
}

public class OrderService(
    IOrderRepository orders,
    IProductRepository products,
    TimeProvider time,
    ILogger<OrderService> logger) : IOrderService
{
    private const decimal FreeShippingThreshold = 100m;

    public async Task<IReadOnlyList<OrderDto>> GetAllAsync(CancellationToken ct)
    {
        var all = await orders.GetAllAsync(ct);
        var result = new List<OrderDto>(all.Count);

        foreach (var order in all)
        {
            var lines = await orders.GetLinesAsync(order.Id, ct);
            result.Add(ToDto(order, lines));
        }

        return result;
    }

    public async Task<OrderDto?> GetByIdAsync(int id, CancellationToken ct)
    {
        var order = await orders.GetByIdAsync(id, ct);
        return order is null ? null : ToDto(order, order.Lines);
    }

    public async Task<OrderDto> CreateAsync(CreateOrderRequest request, CancellationToken ct)
    {
        var productIds = request.Lines.Select(l => l.ProductId).Distinct().ToList();
        var found = await products.GetByIdsAsync(productIds, ct);

        var missing = productIds.Except(found.Select(p => p.Id)).ToList();
        if (missing.Count > 0)
        {
            throw new ArgumentException($"Unknown product id(s): {string.Join(", ", missing)}", nameof(request));
        }

        var order = new Order
        {
            CustomerEmail = request.CustomerEmail.Trim().ToLowerInvariant(),
            Tier = request.Tier,
            CouponCode = request.CouponCode,
            CreatedAtUtc = time.GetUtcNow().UtcDateTime,
        };

        foreach (var line in request.Lines)
        {
            var product = found.Single(p => p.Id == line.ProductId);
            var unitPrice = PricingEngine.Calculate(product, line.Quantity, request.Tier, request.CouponCode);

            order.Lines.Add(new OrderLine
            {
                ProductId = product.Id,
                Product = product,
                Quantity = line.Quantity,
                UnitPrice = unitPrice,
                LineTotal = unitPrice * line.Quantity,
            });
        }

        order.Subtotal = order.Lines.Sum(l => l.LineTotal);
        order.ShippingCost = CalculateShipping(order);
        order.Total = order.Subtotal + order.ShippingCost;

        await orders.AddAsync(order, ct);
        await orders.SaveChangesAsync(ct);

        logger.LogInformation("Order {OrderId} created for {Customer}, total {Total}", order.Id, order.CustomerEmail, order.Total);
        return ToDto(order, order.Lines);
    }

    private static decimal CalculateShipping(Order order)
    {
        if (order.Subtotal >= FreeShippingThreshold)
        {
            return 0m;
        }

        // Shipping is priced by the heaviest item in the box.
        var heaviest = order.Lines.Max(l => l.Product.WeightKg);

        return heaviest switch
        {
            > 20m => 15.00m,
            > 5m => 7.50m,
            _ => 4.99m,
        };
    }

    private static OrderDto ToDto(Order order, IEnumerable<OrderLine> lines) => new(
        order.Id,
        order.CustomerEmail,
        order.CreatedAtUtc,
        order.Subtotal,
        order.ShippingCost,
        order.Total,
        lines.Select(l => new OrderLineDto(l.ProductId, l.Product.Name, l.Quantity, l.UnitPrice, l.LineTotal)).ToList());
}
