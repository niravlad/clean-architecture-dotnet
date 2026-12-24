using Microsoft.EntityFrameworkCore;
using OrderManagement.Application;
using OrderManagement.Domain;

namespace OrderManagement.Infrastructure;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IUnitOfWork
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Order> Orders => Set<Order>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Product>(e =>
        {
            e.HasIndex(p => p.Sku).IsUnique();
            e.Property(p => p.Sku).HasMaxLength(40);
            e.Property(p => p.Name).HasMaxLength(150);
            e.Property(p => p.Price).HasPrecision(12, 2);
            // Optimistic concurrency: two concurrent orders cannot both take the last unit (SQL Server rowversion)
            if (Database.IsSqlServer()) e.Property(p => p.RowVersion).IsRowVersion(); else e.Ignore(p => p.RowVersion);
        });
        b.Entity<Order>(e =>
        {
            e.Property(o => o.CustomerEmail).HasMaxLength(150);
            e.Property(o => o.Status).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(o => o.PlacedAtUtc);
            e.Ignore(o => o.Total);
            e.OwnsMany(o => o.Items, i =>
            {
                i.ToTable("OrderItems");
                i.WithOwner().HasForeignKey("OrderId");
                i.Property<int>("Id");
                i.HasKey("Id");
                i.Property(x => x.Sku).HasMaxLength(40);
                i.Property(x => x.UnitPrice).HasPrecision(12, 2);
                i.Ignore(x => x.LineTotal);
            });
            e.Navigation(o => o.Items).UsePropertyAccessMode(PropertyAccessMode.Field);
        });
    }

    Task IUnitOfWork.SaveChangesAsync(CancellationToken ct) => SaveChangesAsync(ct);
}
