using ProductsApi.Reports;

namespace ProductsApi.Reports.Tests;

// Contract test: finance parses this JSON in Excel. If this test fails, the format changed.
public class SalesReportContractTests
{
    [Fact]
    public void Build_MatchesFinanceContract()
    {
        var lines = new List<SaleLine>
        {
            new("Mechanical Keyboard", "Electronics", 2, 258.00m),
            new("Gift Card - $50", null, 1, 50.00m),
        };

        var json = SalesReportBuilder.Build(2026, 3, lines);

        const string expected = """
            {
              "year": 2026,
              "month": 3,
              "generatedFor": "2026-03-01",
              "status": "Complete",
              "revenue": 308.00,
              "itemsSold": 3,
              "topProduct": "Mechanical Keyboard",
              "categories": [
                {
                  "name": "Electronics",
                  "revenue": 258.00,
                  "itemsSold": 2
                },
                {
                  "name": "Uncategorized",
                  "revenue": 50.00,
                  "itemsSold": 1
                }
              ]
            }
            """;
        Assert.Equal(Normalize(expected), Normalize(json));
    }

    [Fact]
    public void Build_NoSales_OmitsTopProduct()
    {
        var json = SalesReportBuilder.Build(2026, 4, []);

        Assert.DoesNotContain("topProduct", json);
        Assert.Contains("\"status\": \"Empty\"", json);
    }

    private static string Normalize(string json) => json.Replace("\r\n", "\n").Trim();
}
