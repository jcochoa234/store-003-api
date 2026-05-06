using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Store003Api.Api.Authorization;
using Store003Api.Application.Features.Brands.Commands.CreateBrand;
using Store003Api.Application.Features.Brands.Commands.DeleteBrand;
using Store003Api.Application.Features.Brands.Commands.UpdateBrand;
using Store003Api.Application.Features.Brands.DTOs;
using Store003Api.Application.Features.Brands.Queries.GetBrandById;
using Store003Api.Application.Features.Brands.Queries.GetBrands;
using Store003Api.Application.Mediator;
using Store003Api.Domain.Primitives;

namespace Store003Api.Api.Controllers;

[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/[controller]")]
[Produces("application/json")]
public class BrandsController : ApiController
{
    public BrandsController(IMediator mediator) : base(mediator) { }

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.Supervisor)]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CreateBrand([FromBody] CreateBrandCommand command)
    {
        var result = await Mediator.Send(command);
        return result.Match(
            id => CreatedAtAction(nameof(GetBrandById), new { id }, id),
            HandleFailure);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(BrandDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetBrandById(Guid id)
    {
        var result = await Mediator.Send(new GetBrandByIdQuery(id));
        return result.Match(Ok, HandleFailure);
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<BrandDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetBrands(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? search = null,
        [FromQuery] string? sortField = null,
        [FromQuery] string? sortOrder = null,
        [FromQuery] string? status = null)
    {
        var result = await Mediator.Send(new GetBrandsQuery(page, pageSize, search, sortField, sortOrder, status));
        return result.Match(Ok, HandleFailure);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = AuthorizationPolicies.Supervisor)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> UpdateBrand(Guid id, [FromBody] UpdateBrandCommand command)
    {
        if (id != command.Id) return BadRequest();
        var result = await Mediator.Send(command);
        return result.Match(_ => (IActionResult)NoContent(), HandleFailure);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = AuthorizationPolicies.It)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> DeleteBrand(Guid id)
    {
        var result = await Mediator.Send(new DeleteBrandCommand(id));
        return result.Match(_ => (IActionResult)NoContent(), HandleFailure);
    }
}
