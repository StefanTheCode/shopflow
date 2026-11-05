using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ProductsApi.Reports;

public record SaleLine(string ProductName, string? CategoryName, int Quantity, decimal LineTotal);

public enum ReportStatus
{
    Empty,
    Complete
}

public class SalesReport
{
    public int Year { get; set; }
    public int Month { get; set; }
    public DateTime GeneratedFor { get; set; }
    public ReportStatus Status { get; set; }
    public decimal Revenue { get; set; }
    public int ItemsSold { get; set; }
    public string? TopProduct { get; set; }
    public List<CategorySales> Categories { get; set; } = new();
}

public class CategorySales
{
    public string Name { get; set; } = "";
    public decimal Revenue { get; set; }
    public int ItemsSold { get; set; }
}

public static class SalesReportBuilder
{
    // Finance's Excel macro depends on this exact format: camelCase, enums as strings,
    // dates as yyyy-MM-dd, and no null properties. SalesReportContractTests guards it.
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = true,
        // Escape like Newtonsoft.Json did: keep non-ASCII letters and characters like ' & < > as they are.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter(), new DateWithoutTimeConverter() },
    };

    public static string Build(int year, int month, IReadOnlyCollection<SaleLine> lines)
    {
        var report = new SalesReport
        {
            Year = year,
            Month = month,
            GeneratedFor = new DateTime(year, month, 1),
            Status = lines.Count == 0 ? ReportStatus.Empty : ReportStatus.Complete,
            Revenue = lines.Sum(l => l.LineTotal),
            ItemsSold = lines.Sum(l => l.Quantity),
            TopProduct = lines
                .GroupBy(l => l.ProductName)
                .OrderByDescending(g => g.Sum(l => l.LineTotal))
                .Select(g => g.Key)
                .FirstOrDefault(),
            Categories = lines
                .GroupBy(l => l.CategoryName ?? "Uncategorized")
                .Select(g => new CategorySales
                {
                    Name = g.Key,
                    Revenue = g.Sum(l => l.LineTotal),
                    ItemsSold = g.Sum(l => l.Quantity),
                })
                .OrderByDescending(c => c.Revenue)
                .ToList(),
        };

        return JsonSerializer.Serialize(report, Options);
    }
}

// Writes DateTime as "yyyy-MM-dd" (what Newtonsoft's DateFormatString did).
internal sealed class DateWithoutTimeConverter : JsonConverter<DateTime>
{
    private const string Format = "yyyy-MM-dd";

    public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        DateTime.ParseExact(reader.GetString()!, Format, CultureInfo.InvariantCulture);

    public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.ToString(Format, CultureInfo.InvariantCulture));
}
