namespace ProductsApi.Domain;

public class Order
{
    public int Id { get; set; }
    public string CustomerEmail { get; set; } = "";
    public CustomerTier Tier { get; set; }
    public string? CouponCode { get; set; }
    public DateTime CreatedAtUtc { get; set; }

    public decimal Subtotal { get; set; }
    public decimal ShippingCost { get; set; }
    public decimal Total { get; set; }

    public List<OrderLine> Lines { get; set; } = [];
}

public class OrderLine
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal { get; set; }
}

public enum CustomerTier
{
    Regular = 0,
    Silver = 1,
    Gold = 2
}
