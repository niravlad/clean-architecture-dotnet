using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OrderManagement.Application;
using OrderManagement.Domain;

namespace OrderManagement.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<AppDbContext>(o => o.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure()));
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        return services;
    }

    /// <summary>Creates the schema if missing and seeds sample products (demo convenience; use migrations in production).</summary>
    public static async Task InitializeDatabaseAsync(this IServiceProvider sp, CancellationToken ct = default)
    {
        using var scope = sp.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.EnsureCreatedAsync(ct);
        if (await db.Products.AnyAsync(ct)) return;
        db.Products.AddRange(
            Product.Create("KB-100", "Mechanical Keyboard", 4999m, 50),
            Product.Create("MS-200", "Wireless Mouse", 1499m, 120),
            Product.Create("MN-300", "27\" Monitor", 18999m, 15));
        await db.SaveChangesAsync(ct);
    }
}
