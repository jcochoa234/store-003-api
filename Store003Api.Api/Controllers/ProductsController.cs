using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Store003Api.Api.Authorization;
using Store003Api.Application.Features.Products.Commands.CreateProduct;
using Store003Api.Application.Features.Products.Commands.DeleteProduct;
using Store003Api.Application.Features.Products.Commands.UpdateProduct;
using Store003Api.Application.Features.Products.DTOs;
using Store003Api.Application.Features.Products.Queries.GetProductById;
using Store003Api.Application.Features.Products.Queries.GetProducts;
using Store003Api.Application.Mediator;
using Store003Api.Domain.Primitives;

namespace Store003Api.Api.Controllers;

[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/[controller]")]
[Produces("application/json")]
public class ProductsController : ApiController
{
    public ProductsController(IMediator mediator) : base(mediator) { }

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.Supervisor)]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CreateProduct([FromBody] CreateProductCommand command)
    {
        var result = await Mediator.Send(command);
        return result.Match(
            id => CreatedAtAction(nameof(GetProductById), new { id }, id),
            HandleFailure);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ProductDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetProductById(Guid id)
    {
        var result = await Mediator.Send(new GetProductByIdQuery(id));
        return result.Match(Ok, HandleFailure);
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<ProductDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetProducts([FromQuery] int page = 1, [FromQuery] int pageSize = 10, [FromQuery] string? search = null, [FromQuery] string? sortField = null, [FromQuery] string? sortOrder = null, [FromQuery] string? status = null, [FromQuery] string? categoryId = null, [FromQuery] decimal? minPrice = null, [FromQuery] decimal? maxPrice = null, [FromQuery] string? brandId = null)
    {
        var result = await Mediator.Send(new GetProductsQuery(page, pageSize, search, sortField, sortOrder, status, categoryId, minPrice, maxPrice, brandId));
        return result.Match(Ok, HandleFailure);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = AuthorizationPolicies.Supervisor)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> UpdateProduct(Guid id, [FromBody] UpdateProductCommand command)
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
    public async Task<IActionResult> DeleteProduct(Guid id)
    {
        var result = await Mediator.Send(new DeleteProductCommand(id));
        return result.Match(_ => (IActionResult)NoContent(), HandleFailure);
    }
}
