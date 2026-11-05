using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Serialization;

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
    // dates as yyyy-MM-dd, and no null properties.
    private static readonly JsonSerializerSettings Settings = new()
    {
        ContractResolver = new CamelCasePropertyNamesContractResolver(),
        NullValueHandling = NullValueHandling.Ignore,
        DateFormatString = "yyyy-MM-dd",
        Formatting = Formatting.Indented,
        Converters = { new StringEnumConverter() },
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

        return JsonConvert.SerializeObject(report, Settings);
    }
}
