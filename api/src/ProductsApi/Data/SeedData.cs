using Microsoft.EntityFrameworkCore;
using ProductsApi.Domain;

namespace ProductsApi.Data;

public static class SeedData
{
    public static async Task EnsureSeededAsync(AppDbContext db, CancellationToken ct = default)
    {
        if (await db.Products.AnyAsync(ct))
        {
            return;
        }

        var electronics = new Category { Id = 1, Name = "Electronics" };
        var books = new Category { Id = 2, Name = "Books" };
        var home = new Category { Id = 3, Name = "Home" };
        var outdoor = new Category { Id = 4, Name = "Outdoor" };
        db.Categories.AddRange(electronics, books, home, outdoor);

        var created = new DateTime(2026, 1, 15, 9, 0, 0, DateTimeKind.Utc);
        var products = new List<Product>
        {
            new() { Id = 1, Name = "Mechanical Keyboard", Description = "Hot-swappable 75% keyboard with brown switches.", Price = 129.00m, Stock = 42, WeightKg = 1.1m, Category = electronics },
            new() { Id = 2, Name = "4K Monitor 27\"", Description = "27-inch IPS panel, USB-C with 90W power delivery.", Price = 399.00m, Stock = 12, WeightKg = 6.4m, Category = electronics },
            new() { Id = 3, Name = "Noise Cancelling Headphones", Description = "Over-ear, 30h battery, multipoint Bluetooth.", Price = 249.00m, Stock = 25, WeightKg = 0.3m, Category = electronics },
            new() { Id = 4, Name = "USB-C Dock", Description = "Dual HDMI, 2.5G Ethernet, 100W pass-through.", Price = 159.00m, Stock = 3, WeightKg = 0.4m, Category = electronics },
            new() { Id = 5, Name = "Clean Code in C#", Description = "Practical refactoring patterns for .NET teams.", Price = 39.90m, Stock = 80, WeightKg = 0.6m, Category = books },
            new() { Id = 6, Name = "Designing Data-Intensive Apps", Description = "The big ideas behind reliable, scalable systems.", Price = 54.00m, Stock = 31, WeightKg = 1.0m, Category = books },
            new() { Id = 7, Name = "Gift Card - $50", Description = "Digital gift card, delivered by email.", Price = 50.00m, Stock = 1000, WeightKg = 0m, CategoryId = null },
            new() { Id = 8, Name = "Standing Desk", Description = "Electric sit-stand desk, 140x70 cm, memory presets.", Price = 549.00m, Stock = 7, WeightKg = 32.0m, Category = home },
            new() { Id = 9, Name = "Ergonomic Chair", Description = "Mesh back, adjustable lumbar support.", Price = 329.00m, Stock = 9, WeightKg = 18.5m, Category = home },
            new() { Id = 10, Name = "Desk Lamp", Description = "LED lamp with adjustable color temperature.", Price = 45.00m, Stock = 54, WeightKg = 1.2m, Category = home },
            new() { Id = 11, Name = "Coffee Grinder", Description = "Conical burr grinder, 40 grind settings.", Price = 119.00m, Stock = 2, WeightKg = 2.8m, Category = home },
            new() { Id = 12, Name = "Trail Running Shoes", Description = "Waterproof trail shoes with aggressive grip.", Price = 139.00m, Stock = 22, WeightKg = 0.7m, Category = outdoor },
            new() { Id = 13, Name = "Hiking Backpack 30L", Description = "Lightweight daypack with rain cover.", Price = 89.00m, Stock = 15, WeightKg = 1.1m, Category = outdoor },
            new() { Id = 14, Name = "Camping Stove", Description = "Compact gas stove, boils 1L in 3 minutes.", Price = 64.00m, Stock = 4, WeightKg = 0.9m, Category = outdoor },
            new() { Id = 15, Name = "Insulated Bottle 1L", Description = "Keeps drinks cold for 24h, hot for 12h.", Price = 32.00m, Stock = 120, WeightKg = 0.5m, Category = outdoor },
            new() { Id = 16, Name = "Webcam 1080p", Description = "Autofocus webcam with privacy shutter.", Price = 79.00m, Stock = 18, WeightKg = 0.2m, Category = electronics },
        };
        foreach (var product in products)
        {
            product.CreatedAtUtc = created;
        }
        db.Products.AddRange(products);
        await db.SaveChangesAsync(ct);

        // We inserted explicit ids - move the identity sequences past them.
        await db.Database.ExecuteSqlRawAsync(
            "SELECT setval(pg_get_serial_sequence('\"Categories\"', 'Id'), (SELECT MAX(\"Id\") FROM \"Categories\"));" +
            "SELECT setval(pg_get_serial_sequence('\"Products\"', 'Id'), (SELECT MAX(\"Id\") FROM \"Products\"));", ct);

        db.Orders.AddRange(GenerateOrders(products, count: 1000));
        await db.SaveChangesAsync(ct);
    }

    // Deterministic sample orders so every run (and every recording take) looks the same.
    private static IEnumerable<Order> GenerateOrders(IReadOnlyList<Product> products, int count)
    {
        var random = new Random(42);
        var start = new DateTime(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc);

        for (var i = 0; i < count; i++)
        {
            var order = new Order
            {
                CustomerEmail = $"customer{random.Next(1, 60):00}@example.com",
                Tier = (CustomerTier)random.Next(0, 3),
                CreatedAtUtc = start.AddHours(i * 7),
            };

            var lineCount = random.Next(1, 5);
            foreach (var product in products.OrderBy(_ => random.Next()).Take(lineCount))
            {
                var quantity = random.Next(1, 4);
                order.Lines.Add(new OrderLine
                {
                    ProductId = product.Id,
                    Quantity = quantity,
                    UnitPrice = product.Price,
                    LineTotal = product.Price * quantity,
                });
            }

            order.Subtotal = order.Lines.Sum(l => l.LineTotal);
            order.ShippingCost = order.Subtotal >= 100m ? 0m : 4.99m;
            order.Total = order.Subtotal + order.ShippingCost;
            yield return order;
        }
    }
}
