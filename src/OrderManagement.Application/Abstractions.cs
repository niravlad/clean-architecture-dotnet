using OrderManagement.Domain;

namespace OrderManagement.Application;

// Ports: defined by the application, implemented by infrastructure (dependency inversion).
public interface IProductRepository
{
    Task<Product?> GetAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<Product>> GetManyAsync(IEnumerable<Guid> ids, CancellationToken ct);
    Task<bool> SkuExistsAsync(string sku, CancellationToken ct);
    Task<(IReadOnlyList<Product> Items, int Total)> ListAsync(int page, int pageSize, CancellationToken ct);
    void Add(Product product);
}

public interface IOrderRepository
{
    Task<Order?> GetAsync(Guid id, CancellationToken ct);
    Task<(IReadOnlyList<Order> Items, int Total)> ListAsync(int page, int pageSize, CancellationToken ct);
    void Add(Order order);
}

public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken ct);
}
