using ProductsApi.Contracts;
using ProductsApi.Services;

namespace ProductsApi.Tests;

public class OrderCsvTests
{
    private static OrderDto Order(string email) => new(
        Id: 42,
        CustomerEmail: email,
        CreatedAtUtc: new DateTime(2026, 3, 15, 10, 30, 0, DateTimeKind.Utc),
        Subtotal: 1234.5m,
        ShippingCost: 0m,
        Total: 1234.5m,
        Lines: [new OrderLineDto(1, "Mechanical Keyboard", 2, 129m, 258m), new OrderLineDto(5, "Clean Code in C#", 1, 39.9m, 39.9m)]);

    [Fact]
    public void Write_OneOrder_WritesHeaderAndInvariantRow()
    {
        var csv = OrderCsv.Write([Order("ana@example.com")]);

        csv.Should().Be(
            "OrderId,CreatedAtUtc,CustomerEmail,Items,Subtotal,ShippingCost,Total\r\n" +
            "42,2026-03-15T10:30:00Z,ana@example.com,3,1234.50,0.00,1234.50\r\n");
    }

    [Fact]
    public void Write_NoOrders_WritesOnlyTheHeader()
    {
        OrderCsv.Write([]).Should().Be(OrderCsv.Header + "\r\n");
    }

    [Theory]
    [InlineData("a,b@example.com", "\"a,b@example.com\"")]
    [InlineData("say \"hi\"@example.com", "\"say \"\"hi\"\"@example.com\"")]
    public void Field_CommaOrQuote_IsQuoted(string value, string expected)
    {
        OrderCsv.Field(value).Should().Be(expected);
    }

    [Theory]
    [InlineData("=HYPERLINK(\"x\")@evil.com")]
    [InlineData("+1@example.com")]
    [InlineData("@SUM(A1)@example.com")]
    public void Field_StartsLikeAFormula_IsNeutralized(string value)
    {
        OrderCsv.Field(value).TrimStart('"').Should().StartWith("'");
    }
}
