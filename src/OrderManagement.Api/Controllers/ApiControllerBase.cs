using Microsoft.AspNetCore.Mvc;
using OrderManagement.Application;

namespace OrderManagement.Api.Controllers;

[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    /// <summary>Single place that maps application errors to HTTP status codes.</summary>
    protected ActionResult Problem(Error e) => Problem(title: e.Message, statusCode: e.Type switch
    {
        ErrorType.NotFound => StatusCodes.Status404NotFound,
        ErrorType.Conflict => StatusCodes.Status409Conflict,
        _ => StatusCodes.Status400BadRequest
    }, type: e.Code);
}
