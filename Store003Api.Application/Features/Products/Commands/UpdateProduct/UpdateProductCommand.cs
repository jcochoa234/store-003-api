using Store003Api.Application.Mediator;
using Store003Api.Domain.Primitives;

namespace Store003Api.Application.Features.Products.Commands.UpdateProduct;

public record UpdateProductCommand(Guid Id, string Name, decimal Price, Guid CategoryId, Guid? BrandId = null) : IRequest<Result<Unit>>;
