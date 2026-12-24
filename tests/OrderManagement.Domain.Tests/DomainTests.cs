using OrderManagement.Domain;

namespace OrderManagement.Domain.Tests;

public class ProductTests
{
    [Fact] public void Create_normalizes_sku() => Assert.Equal("KB-1", Product.Create(" kb-1 ", "Keyboard", 10, 5).Sku);

    [Theory]
    [InlineData("", "n", 1, 1, "product.sku_required")]
    [InlineData("S", " ", 1, 1, "product.name_required")]
    [InlineData("S", "n", 0, 1, "product.price_invalid")]
    [InlineData("S", "n", 1, -1, "product.stock_invalid")]
    public void Create_rejects_invalid_input(string sku, string name, decimal price, int stock, string code)
        => Assert.Equal(code, Assert.Throws<DomainException>(() => Product.Create(sku, name, price, stock)).Code);

    [Fact] public void Reserve_reduces_stock() { var p = Product.Create("A", "n", 1, 5); p.Reserve(3); Assert.Equal(2, p.StockQuantity); }

    [Fact] public void Reserve_more_than_available_fails_and_keeps_stock()
    {
        var p = Product.Create("A", "n", 1, 2);
        Assert.Equal("product.insufficient_stock", Assert.Throws<DomainException>(() => p.Reserve(3)).Code);
        Assert.Equal(2, p.StockQuantity);
    }
}

public class OrderTests
{
    private static readonly DateTime Now = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact] public void Total_is_sum_of_lines_using_price_snapshot()
    {
        var order = Order.Place("A@B.com", Now);
        var p1 = Product.Create("A", "n", 100m, 10); var p2 = Product.Create("B", "n", 50m, 10);
        order.AddItem(p1, 2); order.AddItem(p2, 1);
        Assert.Equal(250m, order.Total);
        Assert.Equal("a@b.com", order.CustomerEmail);
    }

    [Fact] public void Adding_item_reserves_stock()
    {
        var order = Order.Place("a@b.com", Now); var p = Product.Create("A", "n", 1, 5);
        order.AddItem(p, 4);
        Assert.Equal(1, p.StockQuantity);
    }

    [Fact] public void Same_product_twice_is_rejected()
    {
        var order = Order.Place("a@b.com", Now); var p = Product.Create("A", "n", 1, 5);
        order.AddItem(p, 1);
        Assert.Equal("order.duplicate_product", Assert.Throws<DomainException>(() => order.AddItem(p, 1)).Code);
    }

    [Fact] public void Invalid_email_is_rejected() => Assert.Equal("order.email_invalid", Assert.Throws<DomainException>(() => Order.Place("nope", Now)).Code);

    [Fact] public void Cancelling_twice_fails()
    {
        var order = Order.Place("a@b.com", Now); order.Cancel();
        Assert.Equal("order.already_cancelled", Assert.Throws<DomainException>(order.Cancel).Code);
    }
}
