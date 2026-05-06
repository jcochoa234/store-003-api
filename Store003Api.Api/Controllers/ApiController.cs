using Store003Api.Application.Mediator;
using Microsoft.AspNetCore.Mvc;
using Store003Api.Domain.Primitives;

namespace Store003Api.Api.Controllers;

[ApiController]
public abstract class ApiController : ControllerBase
{
    protected readonly IMediator Mediator;

    protected ApiController(IMediator mediator) => Mediator = mediator;

    protected IActionResult HandleFailure(Error error)
        => error.Type switch
        {
            ErrorType.NotFound => NotFound(new { Error = error.Code, Message = error.Message }),
            ErrorType.Conflict => Conflict(new { Error = error.Code, Message = error.Message }),
            _ => BadRequest(new { Error = error.Code, Message = error.Message })
        };
}
