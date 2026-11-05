using Microsoft.EntityFrameworkCore;
using ProductsApi.Domain;

namespace ProductsApi.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderLine> OrderLines => Set<OrderLine>();
    public DbSet<PolicyChunk> PolicyChunks => Set<PolicyChunk>();
    public DbSet<ReturnRequest> ReturnRequests => Set<ReturnRequest>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("vector");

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

            product.Property(p => p.Embedding).HasColumnType("vector(1536)");
            // HNSW index for cosine distance. 16 products don't need it - 100k do.
            product.HasIndex(p => p.Embedding)
                .HasMethod("hnsw")
                .HasOperators("vector_cosine_ops");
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

        modelBuilder.Entity<PolicyChunk>(chunk =>
        {
            chunk.Property(c => c.Document).HasMaxLength(200);
            chunk.Property(c => c.Section).HasMaxLength(300);
            chunk.Property(c => c.Embedding).HasColumnType("vector(1536)");
            chunk.HasIndex(c => c.Embedding)
                .HasMethod("hnsw")
                .HasOperators("vector_cosine_ops");
        });

        modelBuilder.Entity<ReturnRequest>(request =>
        {
            request.Property(r => r.Reason).HasMaxLength(500);
            request.HasOne<Order>().WithMany().HasForeignKey(r => r.OrderId);
            request.HasOne<Product>().WithMany().HasForeignKey(r => r.ProductId);
            request.HasIndex(r => new { r.OrderId, r.ProductId }).IsUnique();
        });
    }
}
