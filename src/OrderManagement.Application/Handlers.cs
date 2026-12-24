using OrderManagement.Domain;

namespace OrderManagement.Application;

public sealed class CreateProductHandler(IProductRepository products, IUnitOfWork uow)
{
    public async Task<Result<ProductDto>> HandleAsync(CreateProductRequest r, CancellationToken ct)
    {
        try
        {
            var product = Product.Create(r.Sku, r.Name, r.Price, r.StockQuantity);
            if (await products.SkuExistsAsync(product.Sku, ct))
                return new Error("product.sku_exists", $"SKU {product.Sku} already exists.", ErrorType.Conflict);
            products.Add(product);
            await uow.SaveChangesAsync(ct);
            return ProductDto.From(product);
        }
        catch (DomainException ex) { return new Error(ex.Code, ex.Message, ErrorType.Validation); }
    }
}

public sealed class ListProductsHandler(IProductRepository products)
{
    public async Task<PagedResult<ProductDto>> HandleAsync(int page, int pageSize, CancellationToken ct)
    {
        (page, pageSize) = (Math.Max(page, 1), Math.Clamp(pageSize, 1, 100));
        var (items, total) = await products.ListAsync(page, pageSize, ct);
        return new(items.Select(ProductDto.From).ToList(), page, pageSize, total);
    }
}

public sealed class PlaceOrderHandler(IProductRepository products, IOrderRepository orders, IUnitOfWork uow, TimeProvider clock)
{
    public async Task<Result<OrderDto>> HandleAsync(PlaceOrderRequest r, CancellationToken ct)
    {
        if (r.Items is null || r.Items.Count == 0)
            return new Error("order.no_items", "An order needs at least one item.", ErrorType.Validation);

        var found = (await products.GetManyAsync(r.Items.Select(i => i.ProductId).Distinct(), ct)).ToDictionary(p => p.Id);
        var missing = r.Items.FirstOrDefault(i => !found.ContainsKey(i.ProductId));
        if (missing is not null)
            return new Error("order.product_not_found", $"Product {missing.ProductId} was not found.", ErrorType.NotFound);

        try
        {
            var order = Order.Place(r.CustomerEmail, clock.GetUtcNow().UtcDateTime);
            foreach (var line in r.Items) order.AddItem(found[line.ProductId], line.Quantity);   // reserves stock
            orders.Add(order);
            await uow.SaveChangesAsync(ct);   // one transaction: order + stock changes
            return OrderDto.From(order);
        }
        catch (DomainException ex) { return new Error(ex.Code, ex.Message,
            ex.Code == "product.insufficient_stock" ? ErrorType.Conflict : ErrorType.Validation); }
    }
}

public sealed class CancelOrderHandler(IProductRepository products, IOrderRepository orders, IUnitOfWork uow)
{
    public async Task<Result<OrderDto>> HandleAsync(Guid orderId, CancellationToken ct)
    {
        var order = await orders.GetAsync(orderId, ct);
        if (order is null) return new Error("order.not_found", "Order not found.", ErrorType.NotFound);
        try
        {
            order.Cancel();
            var found = (await products.GetManyAsync(order.Items.Select(i => i.ProductId), ct)).ToDictionary(p => p.Id);
            foreach (var item in order.Items) if (found.TryGetValue(item.ProductId, out var p)) p.Restock(item.Quantity);
            await uow.SaveChangesAsync(ct);
            return OrderDto.From(order);
        }
        catch (DomainException ex) { return new Error(ex.Code, ex.Message, ErrorType.Conflict); }
    }
}

public sealed class GetOrderHandler(IOrderRepository orders)
{
    public async Task<Result<OrderDto>> HandleAsync(Guid id, CancellationToken ct) =>
        await orders.GetAsync(id, ct) is { } o ? OrderDto.From(o) : new Error("order.not_found", "Order not found.", ErrorType.NotFound);
}

public sealed class ListOrdersHandler(IOrderRepository orders)
{
    public async Task<PagedResult<OrderDto>> HandleAsync(int page, int pageSize, CancellationToken ct)
    {
        (page, pageSize) = (Math.Max(page, 1), Math.Clamp(pageSize, 1, 100));
        var (items, total) = await orders.ListAsync(page, pageSize, ct);
        return new(items.Select(OrderDto.From).ToList(), page, pageSize, total);
    }
}
