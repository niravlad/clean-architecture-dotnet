using OrderManagement.Domain;

namespace OrderManagement.Application;

public sealed record CreateProductRequest(string Sku, string Name, decimal Price, int StockQuantity);
public sealed record ProductDto(Guid Id, string Sku, string Name, decimal Price, int StockQuantity)
{
    public static ProductDto From(Product p) => new(p.Id, p.Sku, p.Name, p.Price, p.StockQuantity);
}

public sealed record OrderLineRequest(Guid ProductId, int Quantity);
public sealed record PlaceOrderRequest(string CustomerEmail, IReadOnlyList<OrderLineRequest> Items);
public sealed record OrderLineDto(Guid ProductId, string Sku, decimal UnitPrice, int Quantity, decimal LineTotal);
public sealed record OrderDto(Guid Id, string CustomerEmail, string Status, DateTime PlacedAtUtc, decimal Total, IReadOnlyList<OrderLineDto> Items)
{
    public static OrderDto From(Order o) => new(o.Id, o.CustomerEmail, o.Status.ToString(), o.PlacedAtUtc, o.Total,
        o.Items.Select(i => new OrderLineDto(i.ProductId, i.Sku, i.UnitPrice, i.Quantity, i.LineTotal)).ToList());
}
