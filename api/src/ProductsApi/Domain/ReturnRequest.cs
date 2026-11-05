namespace ProductsApi.Domain;

// B4: created by the support agent's create_return_request tool - only after a human approved the call.
public class ReturnRequest
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int ProductId { get; set; }
    public int Quantity { get; set; }
    public string Reason { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; }
}
