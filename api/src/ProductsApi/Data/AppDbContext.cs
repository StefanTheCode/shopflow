using Microsoft.EntityFrameworkCore;
using ProductsApi.Domain;

namespace ProductsApi.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderLine> OrderLines => Set<OrderLine>();
    public DbSet<Promotion> Promotions => Set<Promotion>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>(product =>
        {
            product.Property(p => p.Name).HasMaxLength(120);
            product.Property(p => p.Description).HasMaxLength(2000);
            product.Property(p => p.Price).HasPrecision(18, 2);
            product.Property(p => p.WeightKg).HasPrecision(10, 3);
            product.HasOne(p => p.Category)
                .WithMany(c => c.Products)
                .HasForeignKey(p => p.CategoryId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Category>(category =>
        {
            category.Property(c => c.Name).HasMaxLength(80);
            category.HasIndex(c => c.Name).IsUnique();
        });

        modelBuilder.Entity<Order>(order =>
        {
            order.Property(o => o.CustomerEmail).HasMaxLength(200);
            order.Property(o => o.CouponCode).HasMaxLength(40);
            order.Property(o => o.Subtotal).HasPrecision(18, 2);
            order.Property(o => o.ShippingCost).HasPrecision(18, 2);
            order.Property(o => o.Total).HasPrecision(18, 2);
            order.HasMany(o => o.Lines).WithOne().HasForeignKey(l => l.OrderId);
        });

        modelBuilder.Entity<OrderLine>(line =>
        {
            line.Property(l => l.UnitPrice).HasPrecision(18, 2);
            line.Property(l => l.LineTotal).HasPrecision(18, 2);
        });

        modelBuilder.Entity<Promotion>(promotion =>
        {
            promotion.HasOne(p => p.Category)
                .WithMany()
                .HasForeignKey(p => p.CategoryId)
                .OnDelete(DeleteBehavior.Cascade);
            promotion.HasIndex(p => new { p.CategoryId, p.ValidFrom });
        });
    }
}
