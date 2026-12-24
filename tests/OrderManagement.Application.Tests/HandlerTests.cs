using OrderManagement.Domain;

namespace OrderManagement.Application.Tests;

// Hand-written fakes: no mocking framework needed, tests read like documentation.
sealed class FakeStore : IProductRepository, IOrderRepository, IUnitOfWork
{
    public Dictionary<Guid, Product> Products { get; } = [];
    public Dictionary<Guid, Order> Orders { get; } = [];
    public int Saves { get; private set; }
    Task<Product?> IProductRepository.GetAsync(Guid id, CancellationToken ct) => Task.FromResult(Products.GetValueOrDefault(id));
    Task<IReadOnlyList<Product>> IProductRepository.GetManyAsync(IEnumerable<Guid> ids, CancellationToken ct)
        => Task.FromResult<IReadOnlyList<Product>>(ids.Where(Products.ContainsKey).Select(i => Products[i]).ToList());
    Task<bool> IProductRepository.SkuExistsAsync(string sku, CancellationToken ct) => Task.FromResult(Products.Values.Any(p => p.Sku == sku));
    Task<(IReadOnlyList<Product>, int)> IProductRepository.ListAsync(int page, int size, CancellationToken ct)
        => Task.FromResult<(IReadOnlyList<Product>, int)>((Products.Values.Skip((page - 1) * size).Take(size).ToList(), Products.Count));
    void IProductRepository.Add(Product p) => Products[p.Id] = p;
    Task<Order?> IOrderRepository.GetAsync(Guid id, CancellationToken ct) => Task.FromResult(Orders.GetValueOrDefault(id));
    Task<(IReadOnlyList<Order>, int)> IOrderRepository.ListAsync(int page, int size, CancellationToken ct)
        => Task.FromResult<(IReadOnlyList<Order>, int)>((Orders.Values.Skip((page - 1) * size).Take(size).ToList(), Orders.Count));
    void IOrderRepository.Add(Order o) => Orders[o.Id] = o;
    Task IUnitOfWork.SaveChangesAsync(CancellationToken ct) { Saves++; return Task.CompletedTask; }
}

public class HandlerTests
{
    private readonly FakeStore _store = new();
    private readonly CancellationToken _ct = CancellationToken.None;
    private Product Seed(string sku, decimal price, int stock) { var p = Product.Create(sku, sku, price, stock); _store.Products[p.Id] = p; return p; }
    private PlaceOrderHandler Place() => new(_store, _store, _store, TimeProvider.System);

    [Fact] public async Task Placing_an_order_succeeds_reserves_stock_and_saves_once()
    {
        var p = Seed("A", 100m, 5);
        var r = await Place().HandleAsync(new("c@x.com", [new(p.Id, 2)]), _ct);
        Assert.True(r.IsSuccess);
        Assert.Equal(200m, r.Value!.Total);
        Assert.Equal(3, p.StockQuantity);
        Assert.Equal(1, _store.Saves);
    }

    [Fact] public async Task Insufficient_stock_is_a_conflict_and_nothing_is_saved()
    {
        var p = Seed("A", 100m, 1);
        var r = await Place().HandleAsync(new("c@x.com", [new(p.Id, 2)]), _ct);
        Assert.Equal(ErrorType.Conflict, r.Error!.Type);
        Assert.Equal(0, _store.Saves);
        Assert.Empty(_store.Orders);
    }

    [Fact] public async Task Unknown_product_is_not_found()
    {
        var r = await Place().HandleAsync(new("c@x.com", [new(Guid.NewGuid(), 1)]), _ct);
        Assert.Equal(ErrorType.NotFound, r.Error!.Type);
    }

    [Fact] public async Task Empty_order_is_a_validation_error()
        => Assert.Equal(ErrorType.Validation, (await Place().HandleAsync(new("c@x.com", []), _ct)).Error!.Type);

    [Fact] public async Task Cancelling_restores_stock()
    {
        var p = Seed("A", 10m, 5);
        var placed = await Place().HandleAsync(new("c@x.com", [new(p.Id, 4)]), _ct);
        var r = await new CancelOrderHandler(_store, _store, _store).HandleAsync(placed.Value!.Id, _ct);
        Assert.Equal("Cancelled", r.Value!.Status);
        Assert.Equal(5, p.StockQuantity);
    }

    [Fact] public async Task Cancelling_twice_is_a_conflict_and_does_not_restock_twice()
    {
        var p = Seed("A", 10m, 5);
        var placed = await Place().HandleAsync(new("c@x.com", [new(p.Id, 4)]), _ct);
        var cancel = new CancelOrderHandler(_store, _store, _store);
        await cancel.HandleAsync(placed.Value!.Id, _ct);
        var second = await cancel.HandleAsync(placed.Value.Id, _ct);
        Assert.Equal(ErrorType.Conflict, second.Error!.Type);
        Assert.Equal(5, p.StockQuantity);
    }

    [Fact] public async Task Duplicate_sku_is_a_conflict()
    {
        Seed("A", 1, 1);
        var r = await new CreateProductHandler(_store, _store).HandleAsync(new("a", "dup", 5, 1), _ct);
        Assert.Equal(ErrorType.Conflict, r.Error!.Type);
    }
}
