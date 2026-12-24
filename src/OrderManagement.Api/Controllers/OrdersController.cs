using Microsoft.AspNetCore.Mvc;
using OrderManagement.Application;

namespace OrderManagement.Api.Controllers;

[Route("api/orders")]
public sealed class OrdersController : ApiControllerBase
{
    [HttpGet]
    public async Task<PagedResult<OrderDto>> List([FromServices] ListOrdersHandler h, CancellationToken ct, int page = 1, int pageSize = 20)
        => await h.HandleAsync(page, pageSize, ct);

    [HttpGet("{id:guid}", Name = "GetOrder")]
    [ProducesResponseType<OrderDto>(200), ProducesResponseType(404)]
    public async Task<ActionResult> Get(Guid id, [FromServices] GetOrderHandler h, CancellationToken ct)
    {
        var r = await h.HandleAsync(id, ct);
        return r.IsSuccess ? Ok(r.Value) : Problem(r.Error!);
    }

    /// <summary>Places an order and reserves stock atomically.</summary>
    [HttpPost]
    [ProducesResponseType<OrderDto>(201), ProducesResponseType(400), ProducesResponseType(404), ProducesResponseType(409)]
    public async Task<ActionResult> Place(PlaceOrderRequest request, [FromServices] PlaceOrderHandler h, CancellationToken ct)
    {
        var r = await h.HandleAsync(request, ct);
        return r.IsSuccess ? CreatedAtRoute("GetOrder", new { id = r.Value!.Id }, r.Value) : Problem(r.Error!);
    }

    /// <summary>Cancels an order and returns its stock.</summary>
    [HttpPost("{id:guid}/cancel")]
    [ProducesResponseType<OrderDto>(200), ProducesResponseType(404), ProducesResponseType(409)]
    public async Task<ActionResult> Cancel(Guid id, [FromServices] CancelOrderHandler h, CancellationToken ct)
    {
        var r = await h.HandleAsync(id, ct);
        return r.IsSuccess ? Ok(r.Value) : Problem(r.Error!);
    }
}
