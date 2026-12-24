namespace OrderManagement.Domain;

public enum OrderStatus { Placed = 1, Cancelled = 2 }

public sealed class OrderItem
{
    private OrderItem() { }
    internal OrderItem(Guid productId, string sku, decimal unitPrice, int quantity)
        => (ProductId, Sku, UnitPrice, Quantity) = (productId, sku, unitPrice, quantity);

    public Guid ProductId { get; private set; }
    public string Sku { get; private set; } = "";
    public decimal UnitPrice { get; private set; }   // price snapshot at purchase time
    public int Quantity { get; private set; }
    public decimal LineTotal => UnitPrice * Quantity;
}

public sealed class Order : Entity
{
    private readonly List<OrderItem> _items = [];
    private Order() { }

    public string CustomerEmail { get; private set; } = "";
    public OrderStatus Status { get; private set; }
    public DateTime PlacedAtUtc { get; private set; }
    public IReadOnlyList<OrderItem> Items => _items;
    public decimal Total => _items.Sum(i => i.LineTotal);

    public static Order Place(string customerEmail, DateTime nowUtc)
    {
        if (string.IsNullOrWhiteSpace(customerEmail) || !customerEmail.Contains('@'))
            throw new DomainException("order.email_invalid", "A valid customer e-mail is required.");
        return new Order { CustomerEmail = customerEmail.Trim().ToLowerInvariant(), Status = OrderStatus.Placed, PlacedAtUtc = nowUtc };
    }

    /// <summary>Adds a line and reserves stock in one domain operation, so the two can never drift apart.</summary>
    public void AddItem(Product product, int quantity)
    {
        if (Status != OrderStatus.Placed) throw new DomainException("order.not_editable", "Only placed orders can be changed.");
        if (_items.Any(i => i.ProductId == product.Id)) throw new DomainException("order.duplicate_product", $"{product.Sku} is already on this order.");
        product.Reserve(quantity);
        _items.Add(new OrderItem(product.Id, product.Sku, product.Price, quantity));
    }

    public void Cancel()
    {
        if (Status == OrderStatus.Cancelled) throw new DomainException("order.already_cancelled", "Order is already cancelled.");
        Status = OrderStatus.Cancelled;
    }
}
