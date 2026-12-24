using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OrderManagement.Application;
using OrderManagement.Infrastructure;

namespace OrderManagement.Api.Tests;

/// <summary>Boots the real ASP.NET pipeline, swapping SQL Server for an in-memory SQLite database.</summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _conn = new("DataSource=:memory:");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        _conn.Open();
        builder.ConfigureServices(s =>
        {
            s.RemoveAll<DbContextOptions<AppDbContext>>();
            s.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            s.AddDbContext<AppDbContext>(o => o.UseSqlite(_conn));
        });
    }

    public async Task InitAsync()
    {
        using var scope = Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreatedAsync();
    }

    protected override void Dispose(bool disposing) { base.Dispose(disposing); if (disposing) _conn.Dispose(); }
}

public class ApiTests : IClassFixture<ApiFactory>, IAsyncLifetime
{
    private readonly ApiFactory _factory;
    private readonly HttpClient _http;
    public ApiTests(ApiFactory f) { _factory = f; _http = f.CreateClient(); }
    public Task InitializeAsync() => _factory.InitAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private async Task<ProductDto> NewProduct(int stock, decimal price = 10m)
    {
        var res = await _http.PostAsJsonAsync("/api/products", new CreateProductRequest($"SKU-{Guid.NewGuid():N}"[..14], "Thing", price, stock));
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        return (await res.Content.ReadFromJsonAsync<ProductDto>())!;
    }

    [Fact] public async Task Health_endpoint_reports_healthy()
        => Assert.Equal(HttpStatusCode.OK, (await _http.GetAsync("/health")).StatusCode);

    [Fact] public async Task Full_order_lifecycle_updates_stock()
    {
        var p = await NewProduct(stock: 5, price: 20m);
        var placed = await _http.PostAsJsonAsync("/api/orders", new PlaceOrderRequest("buyer@example.com", [new(p.Id, 3)]));
        Assert.Equal(HttpStatusCode.Created, placed.StatusCode);
        var order = (await placed.Content.ReadFromJsonAsync<OrderDto>())!;
        Assert.Equal(60m, order.Total);

        var afterPlace = await _http.GetFromJsonAsync<PagedResult<ProductDto>>("/api/products?pageSize=100");
        Assert.Equal(2, afterPlace!.Items.Single(x => x.Id == p.Id).StockQuantity);

        var cancel = await _http.PostAsync($"/api/orders/{order.Id}/cancel", null);
        Assert.Equal(HttpStatusCode.OK, cancel.StatusCode);
        var afterCancel = await _http.GetFromJsonAsync<PagedResult<ProductDto>>("/api/products?pageSize=100");
        Assert.Equal(5, afterCancel!.Items.Single(x => x.Id == p.Id).StockQuantity);

        Assert.Equal(HttpStatusCode.Conflict, (await _http.PostAsync($"/api/orders/{order.Id}/cancel", null)).StatusCode);
    }

    [Fact] public async Task Ordering_more_than_stock_returns_409_problem_details()
    {
        var p = await NewProduct(stock: 1);
        var res = await _http.PostAsJsonAsync("/api/orders", new PlaceOrderRequest("a@b.com", [new(p.Id, 2)]));
        Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);
        Assert.Equal("application/problem+json", res.Content.Headers.ContentType!.MediaType);
    }

    [Fact] public async Task Duplicate_sku_returns_409()
    {
        var p = await NewProduct(1);
        var res = await _http.PostAsJsonAsync("/api/products", new CreateProductRequest(p.Sku, "again", 5, 1));
        Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);
    }

    [Fact] public async Task Unknown_order_returns_404() => Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync($"/api/orders/{Guid.NewGuid()}")).StatusCode);

    [Fact] public async Task Invalid_product_returns_400()
        => Assert.Equal(HttpStatusCode.BadRequest, (await _http.PostAsJsonAsync("/api/products", new CreateProductRequest("X", "n", -5, 1))).StatusCode);
}
