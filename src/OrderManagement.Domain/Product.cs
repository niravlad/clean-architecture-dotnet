namespace OrderManagement.Domain;

public sealed class Product : Entity
{
    private Product() { }   // EF Core

    public string Sku { get; private set; } = "";
    public string Name { get; private set; } = "";
    public decimal Price { get; private set; }
    public int StockQuantity { get; private set; }
    public byte[]? RowVersion { get; private set; }   // optimistic concurrency token (SQL Server)

    public static Product Create(string sku, string name, decimal price, int stockQuantity)
    {
        if (string.IsNullOrWhiteSpace(sku)) throw new DomainException("product.sku_required", "SKU is required.");
        if (string.IsNullOrWhiteSpace(name)) throw new DomainException("product.name_required", "Name is required.");
        if (price <= 0) throw new DomainException("product.price_invalid", "Price must be greater than zero.");
        if (stockQuantity < 0) throw new DomainException("product.stock_invalid", "Stock cannot be negative.");
        return new Product { Sku = sku.Trim().ToUpperInvariant(), Name = name.Trim(), Price = price, StockQuantity = stockQuantity };
    }

    public void Reserve(int quantity)
    {
        if (quantity <= 0) throw new DomainException("product.quantity_invalid", "Quantity must be greater than zero.");
        if (quantity > StockQuantity)
            throw new DomainException("product.insufficient_stock", $"Only {StockQuantity} unit(s) of {Sku} available.");
        StockQuantity -= quantity;
    }

    public void Restock(int quantity)
    {
        if (quantity <= 0) throw new DomainException("product.quantity_invalid", "Quantity must be greater than zero.");
        StockQuantity += quantity;
    }
}
