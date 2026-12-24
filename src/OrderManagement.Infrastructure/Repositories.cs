using Microsoft.EntityFrameworkCore;
using OrderManagement.Application;
using OrderManagement.Domain;

namespace OrderManagement.Infrastructure;

internal sealed class ProductRepository(AppDbContext db) : IProductRepository
{
    public Task<Product?> GetAsync(Guid id, CancellationToken ct) => db.Products.FirstOrDefaultAsync(p => p.Id == id, ct);
    public async Task<IReadOnlyList<Product>> GetManyAsync(IEnumerable<Guid> ids, CancellationToken ct)
    { var list = ids.ToList(); return await db.Products.Where(p => list.Contains(p.Id)).ToListAsync(ct); }
    public Task<bool> SkuExistsAsync(string sku, CancellationToken ct) => db.Products.AnyAsync(p => p.Sku == sku, ct);
    public async Task<(IReadOnlyList<Product>, int)> ListAsync(int page, int pageSize, CancellationToken ct)
    {
        var total = await db.Products.CountAsync(ct);
        var items = await db.Products.AsNoTracking().OrderBy(p => p.Sku).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return (items, total);
    }
    public void Add(Product product) => db.Products.Add(product);
}

internal sealed class OrderRepository(AppDbContext db) : IOrderRepository
{
    public Task<Order?> GetAsync(Guid id, CancellationToken ct) => db.Orders.FirstOrDefaultAsync(o => o.Id == id, ct);
    public async Task<(IReadOnlyList<Order>, int)> ListAsync(int page, int pageSize, CancellationToken ct)
    {
        var total = await db.Orders.CountAsync(ct);
        var items = await db.Orders.AsNoTracking().OrderByDescending(o => o.PlacedAtUtc).ThenBy(o => o.Id)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return (items, total);
    }
    public void Add(Order order) => db.Orders.Add(order);
}
