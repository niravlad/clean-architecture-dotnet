using Microsoft.AspNetCore.Mvc;
using OrderManagement.Application;

namespace OrderManagement.Api.Controllers;

[Route("api/products")]
public sealed class ProductsController : ApiControllerBase
{
    [HttpGet]
    public async Task<PagedResult<ProductDto>> List([FromServices] ListProductsHandler h, CancellationToken ct, int page = 1, int pageSize = 20)
        => await h.HandleAsync(page, pageSize, ct);

    [HttpPost]
    [ProducesResponseType<ProductDto>(201), ProducesResponseType(400), ProducesResponseType(409)]
    public async Task<ActionResult> Create(CreateProductRequest request, [FromServices] CreateProductHandler h, CancellationToken ct)
    {
        var r = await h.HandleAsync(request, ct);
        return r.IsSuccess ? Created($"/api/products/{r.Value!.Id}", r.Value) : Problem(r.Error!);
    }
}
