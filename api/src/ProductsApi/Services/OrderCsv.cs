using System.Globalization;
using System.Text;
using ProductsApi.Contracts;

namespace ProductsApi.Services;

// Orders as CSV for the finance team: one row per order, invariant culture, RFC 4180 quoting.
public static class OrderCsv
{
    public const string Header = "OrderId,CreatedAtUtc,CustomerEmail,Items,Subtotal,ShippingCost,Total";

    public static string Write(IEnumerable<OrderDto> orders)
    {
        var csv = new StringBuilder();
        csv.Append(Header).Append("\r\n");

        foreach (var order in orders)
        {
            csv.AppendJoin(',',
                order.Id.ToString(CultureInfo.InvariantCulture),
                order.CreatedAtUtc.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture),
                Field(order.CustomerEmail),
                order.Lines.Sum(l => l.Quantity).ToString(CultureInfo.InvariantCulture),
                Money(order.Subtotal),
                Money(order.ShippingCost),
                Money(order.Total));
            csv.Append("\r\n");
        }

        return csv.ToString();
    }

    private static string Money(decimal value) => value.ToString("0.00", CultureInfo.InvariantCulture);

    // Text values: quote when needed, and neutralize spreadsheet formulas (=, +, -, @) so a
    // customer-controlled value can't run as a formula when finance opens the file in Excel.
    internal static string Field(string value)
    {
        if (value.Length > 0 && "=+-@\t\r".Contains(value[0]))
        {
            value = "'" + value;
        }

        return value.IndexOfAny([',', '"', '\r', '\n']) >= 0
            ? "\"" + value.Replace("\"", "\"\"") + "\""
            : value;
    }
}
