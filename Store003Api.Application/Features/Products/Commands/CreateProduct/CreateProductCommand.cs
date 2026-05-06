using Store003Api.Application.Mediator;
using Store003Api.Domain.Primitives;

namespace Store003Api.Application.Features.Products.Commands.CreateProduct;

public record CreateProductCommand(string Name, decimal Price, Guid CategoryId, Guid? BrandId = null) : IRequest<Result<Guid>>;
